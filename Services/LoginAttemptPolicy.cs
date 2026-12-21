// File: MathWorldAPI/Services/LoginAttemptPolicy.cs
// Description: Server-controlled adaptive login risk policy.
//
// Owns the decision "does THIS login attempt need an additional security
// challenge or temporary throttle?" using bounded, expiring, in-memory
// counters. The decision never depends on client-supplied platform
// identifiers, headers or tokens: only on the normalized account identifier
// and the connection client IP (trusted via ForwardedHeaders on Render).
//
// v002: throttling uses REAL expiring deadlines. When a threshold is crossed,
// a ThrottleUntil timestamp is stored on the bucket; Evaluate returns the
// remaining seconds as Retry-After and refuses nothing after the deadline.
// The historical failure count alone never re-blocks a client, so waiting
// out the published Retry-After always leads to an accepted attempt and no
// accidental prolonged lockout. A credential failure AFTER an expired
// deadline escalates the delay level; success clears the account deadline.
//
// v003: Evaluate collects EVERY active deadline (account AND IP) before it
// may return a challenge. Overlapping deadlines throttle with the LONGEST
// remaining wait, so CAPTCHA_REQUIRED can never mask an active block and
// Retry-After never under-reports the real wait. Regression tests for the
// overlapping cases live in tests/MathWorld.AuthPolicySmoke.
//
// Storage is deliberately process-local (no new infrastructure). Render free
// instances run one API process; a restart resets counters, which only
// loosens protection for a few minutes and is documented in TEST-RESULTS.md.
// Horizontal scaling would require shared state before this policy stays
// strict across instances.

namespace MathWorldAPI.Services;

public enum LoginRiskAction
{
    /// <summary>Ordinary attempt: continue with credentials only.</summary>
    Allow,

    /// <summary>Attempt must present a valid CAPTCHA token before credentials run.</summary>
    RequireCaptcha,

    /// <summary>Progressive temporary throttling; credentials are not checked.</summary>
    Throttle
}

public sealed record LoginRiskDecision(
    LoginRiskAction Action,
    /// <summary>Suggested Retry-After seconds for throttled attempts; zero otherwise.</summary>
    int RetryAfterSeconds,
    /// <summary>Machine-readable reason, safe for logs. Never contains the email.</summary>
    string Reason)
{
    public static readonly LoginRiskDecision AllowAll = new(LoginRiskAction.Allow, 0, "no-history");
}

/// <summary>Configurable thresholds for <see cref="LoginAttemptPolicy"/>.</summary>
public sealed class LoginAttemptPolicyOptions
{
    public int AccountChallengeThreshold { get; init; } = 3;
    public int AccountChallengeWindowMinutes { get; init; } = 10;
    public int AccountThrottleThreshold { get; init; } = 5;
    public int AccountThrottleWindowMinutes { get; init; } = 15;
    public int BaseThrottleSeconds { get; init; } = 30;
    public int MaxThrottleSeconds { get; init; } = 900;
    /// <summary>Distinct failed accounts per IP before that IP needs a challenge.
    /// Deliberately high so one school NAT is not flagged during morning logins.</summary>
    public int IpChallengeDistinctAccounts { get; init; } = 8;
    /// <summary>Total failures per IP inside the throttle window before IP throttling.</summary>
    public int IpThrottleThreshold { get; init; } = 40;
    public int IpThrottleWindowMinutes { get; init; } = 15;
    public int MaxAccountEntries { get; init; } = 20000;
    public int MaxIpEntries { get; init; } = 20000;
    /// <summary>Maximum events kept per bucket; older events are dropped first.</summary>
    public int MaxEventsPerBucket { get; init; } = 64;
}

/// <summary>
/// Expiring failure ledger for one account or IP. The linked list holds the
/// recent failure events used for challenge decisions; ThrottleUntil is the
/// ACTIVE throttle deadline and ThrottleLevel the progressive delay index.
/// </summary>
internal sealed class FailureBucket
{
    public LinkedList<FailureEvent> Events { get; } = new();
    public DateTimeOffset ThrottleUntil { get; set; } = DateTimeOffset.MinValue;
    public int ThrottleLevel { get; set; }
}

/// <summary>One failed login event attributed to an account (and IP when known).</summary>
internal sealed record FailureEvent(DateTimeOffset At, string Account);

/// <summary>
/// Thread-safe, bounded, expiring failure ledger and risk evaluator. No
/// database, no network, no background timers: state is pruned lazily on
/// every call, so a burst of abuse cannot grow memory without bound and a
/// quiet system keeps zero allocations beyond the dictionaries themselves.
/// </summary>
public sealed class LoginAttemptPolicy
{
    private readonly object _gate = new();
    private readonly Dictionary<string, FailureBucket> _accountFailures =
        new(StringComparer.Ordinal);
    private readonly Dictionary<string, FailureBucket> _ipFailures =
        new(StringComparer.Ordinal);
    private readonly LoginAttemptPolicyOptions _options;

    public LoginAttemptPolicy(LoginAttemptPolicyOptions? options = null)
    {
        _options = options ?? new LoginAttemptPolicyOptions();
    }

    /// <summary>
    /// Evaluates the risk action for the next attempt of this account+IP pair.
    /// Must be called BEFORE credentials are checked. Creates no state, so
    /// successful fresh logins never allocate memory.
    /// </summary>
    /// <remarks>
    /// v003 ordering contract: EVERY active throttle deadline (account AND IP)
    /// is evaluated BEFORE any challenge decision is returned. A challenge
    /// (CAPTCHA_REQUIRED) must never mask an active throttle: a challenge
    /// answer would run credentials into an account whose IP deadline is
    /// still blocking, and the response would carry Retry-After 0 even
    /// though waiting is required. When deadlines overlap, the decision is
    /// Throttle with the LONGEST remaining wait — the shorter deadline
    /// clearing earlier does not let the attempt succeed, and publishing the
    /// longer wait prevents clients from hammering the endpoint again the
    /// moment the short deadline expires.
    /// </remarks>
    public LoginRiskDecision Evaluate(string? normalizedAccount, string? clientIp, DateTimeOffset now)
    {
        lock (_gate)
        {
            PruneExpired(now);

            // ---- Phase 1: collect ALL active throttle deadlines ----------
            int? accountRemaining = null;
            int accountLevel = 0;
            if (!string.IsNullOrWhiteSpace(normalizedAccount) &&
                _accountFailures.TryGetValue(normalizedAccount, out var accountBucket) &&
                accountBucket.ThrottleUntil > now)
            {
                accountRemaining = Math.Max(1, (int)Math.Ceiling(
                    (accountBucket.ThrottleUntil - now).TotalSeconds));
                accountLevel = accountBucket.ThrottleLevel;
            }

            int? ipRemaining = null;
            int ipLevel = 0;
            if (!string.IsNullOrWhiteSpace(clientIp) &&
                _ipFailures.TryGetValue(clientIp, out var ipBucket) &&
                ipBucket.ThrottleUntil > now)
            {
                ipRemaining = Math.Max(1, (int)Math.Ceiling(
                    (ipBucket.ThrottleUntil - now).TotalSeconds));
                ipLevel = ipBucket.ThrottleLevel;
            }

            // ---- Phase 2: any active deadline throttles, whichever side ---
            if (accountRemaining is int || ipRemaining is int)
            {
                // At least one deadline is active; the published wait is the
                // LONGEST remaining deadline (?? 0 only fills the absent side).
                var remaining = Math.Max(accountRemaining ?? 0, ipRemaining ?? 0);
                var bothActive = accountRemaining is int && ipRemaining is int;
                var reason = bothActive
                    ? $"throttle:account:L{accountLevel}+ip:L{ipLevel}"
                    : accountRemaining is int
                        ? $"account-throttle:{accountLevel}"
                        : $"ip-throttle:{ipLevel}";
                return new LoginRiskDecision(
                    LoginRiskAction.Throttle,
                    remaining,
                    reason);
            }

            // ---- Phase 3: no active deadline; challenge decisions --------
            if (!string.IsNullOrWhiteSpace(normalizedAccount) &&
                _accountFailures.TryGetValue(normalizedAccount, out var challengeBucket))
            {
                var challengeFrom = now.AddMinutes(-_options.AccountChallengeWindowMinutes);
                var challengeFailures = CountSince(challengeBucket.Events, challengeFrom);
                if (challengeFailures >= _options.AccountChallengeThreshold)
                {
                    return new LoginRiskDecision(
                        LoginRiskAction.RequireCaptcha,
                        0,
                        $"account-failures:{challengeFailures}");
                }
            }

            if (!string.IsNullOrWhiteSpace(clientIp) &&
                _ipFailures.TryGetValue(clientIp, out var distinctBucket))
            {
                // Distributed guessing: many DIFFERENT accounts failing from one
                // network. A challenge (not a block) keeps shared school networks
                // usable while raising the attacker's cost.
                var distinctFrom = now.AddMinutes(-_options.IpThrottleWindowMinutes);
                var distinct = CountDistinctAccounts(distinctBucket.Events, distinctFrom);
                if (distinct >= _options.IpChallengeDistinctAccounts)
                {
                    return new LoginRiskDecision(
                        LoginRiskAction.RequireCaptcha,
                        0,
                        $"ip-distinct-accounts:{distinct}");
                }
            }

            return LoginRiskDecision.AllowAll;
        }
    }

    /// <summary>
    /// Records one failed credential attempt. Both identifiers are optional so
    /// malformed or proxied requests still count where attribution exists.
    /// When the recorded failure crosses a throttle threshold, a REAL deadline
    /// is armed. A failure recorded while a deadline is still active does NOT
    /// extend it (throttled requests never reach credential checks, so this is
    /// defense in depth against deadline-extension abuse); only a failure
    /// AFTER an expired deadline escalates the progressive level.
    /// </summary>
    public void RecordFailure(string? normalizedAccount, string? clientIp, DateTimeOffset now)
    {
        lock (_gate)
        {
            PruneExpired(now);

            if (!string.IsNullOrWhiteSpace(normalizedAccount))
            {
                var accountBucket = GetOrCreateBucket(_accountFailures, normalizedAccount);
                accountBucket.Events.AddLast(new FailureEvent(now, normalizedAccount));
                TrimEvents(accountBucket);

                var throttleFrom = now.AddMinutes(-_options.AccountThrottleWindowMinutes);
                var throttleFailures = CountSince(accountBucket.Events, throttleFrom);
                // Arm a REAL deadline when (a) the windowed failure count crosses
                // the threshold, or (b) the account already served a deadline
                // (ThrottleLevel > 0) and fails again after it expired — a
                // repeated failure after the published wait re-escalates even if
                // older events have fallen out of the window. A failure recorded
                // while a deadline is ACTIVE never extends it.
                if (accountBucket.ThrottleUntil <= now &&
                    (throttleFailures >= _options.AccountThrottleThreshold ||
                     accountBucket.ThrottleLevel > 0))
                {
                    accountBucket.ThrottleLevel++;
                    accountBucket.ThrottleUntil =
                        now.AddSeconds(ProgressiveDelay(accountBucket.ThrottleLevel));
                }
            }

            if (!string.IsNullOrWhiteSpace(clientIp))
            {
                var accountKey = normalizedAccount ?? string.Empty;
                var ipBucket = GetOrCreateBucket(_ipFailures, clientIp);
                ipBucket.Events.AddLast(new FailureEvent(now, accountKey));
                TrimEvents(ipBucket);

                var ipThrottleFrom = now.AddMinutes(-_options.IpThrottleWindowMinutes);
                var ipFailures = CountSince(ipBucket.Events, ipThrottleFrom);
                if (ipBucket.ThrottleUntil <= now &&
                    (ipFailures >= _options.IpThrottleThreshold ||
                     ipBucket.ThrottleLevel > 0))
                {
                    ipBucket.ThrottleLevel++;
                    ipBucket.ThrottleUntil =
                        now.AddSeconds(ProgressiveDelay(ipBucket.ThrottleLevel));
                }
            }
        }
    }

    /// <summary>
    /// Clears ONLY the failed-account history and throttle deadline for one
    /// successful credential match. IP-level counters are intentionally kept:
    /// a single success must never reset broader abuse detection (credential-
    /// stuffing victims stay protected even after one lucky guess).
    /// </summary>
    public void RecordSuccess(string? normalizedAccount)
    {
        if (string.IsNullOrWhiteSpace(normalizedAccount)) return;
        lock (_gate)
        {
            _accountFailures.Remove(normalizedAccount);
        }
    }

    /// <summary>Operations hook: current number of tracked buckets.</summary>
    public (int Accounts, int Ips) TrackedBuckets
    {
        get
        {
            lock (_gate)
            {
                return (_accountFailures.Count, _ipFailures.Count);
            }
        }
    }

    /// <summary>Test/operations hook: remaining throttle seconds for an account.</summary>
    public int AccountThrottleRemaining(string normalizedAccount, DateTimeOffset now)
    {
        lock (_gate)
        {
            if (!_accountFailures.TryGetValue(normalizedAccount, out var bucket) ||
                bucket.ThrottleUntil <= now)
            {
                return 0;
            }
            return (int)Math.Ceiling((bucket.ThrottleUntil - now).TotalSeconds);
        }
    }

    private FailureBucket GetOrCreateBucket(
        Dictionary<string, FailureBucket> buckets, string key)
    {
        if (!buckets.TryGetValue(key, out var bucket))
        {
            var maxEntries = ReferenceEquals(buckets, _accountFailures)
                ? _options.MaxAccountEntries
                : _options.MaxIpEntries;
            if (buckets.Count >= maxEntries)
            {
                DropOldestBucket(buckets);
            }
            bucket = new FailureBucket();
            buckets[key] = bucket;
        }
        return bucket;
    }

    private void TrimEvents(FailureBucket bucket)
    {
        while (bucket.Events.Count > _options.MaxEventsPerBucket)
        {
            bucket.Events.RemoveFirst();
        }
    }

    private int ProgressiveDelay(int level)
    {
        // Level 1 (the first deadline) waits BaseThrottleSeconds, level 2
        // doubles, and so on, capped at MaxThrottleSeconds. Deadlines always
        // expire: nothing here can outlast repeated new failures, and a
        // successful login clears the account deadline immediately.
        var shift = Math.Clamp(level - 1, 0, 5);
        return Math.Min(_options.MaxThrottleSeconds, _options.BaseThrottleSeconds * (1 << shift));
    }

    private static int CountSince(LinkedList<FailureEvent> events, DateTimeOffset from)
    {
        var count = 0;
        foreach (var item in events)
        {
            if (item.At >= from) count++;
        }
        return count;
    }

    private static int CountDistinctAccounts(LinkedList<FailureEvent> events, DateTimeOffset from)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in events)
        {
            if (item.At >= from && item.Account.Length > 0)
            {
                seen.Add(item.Account);
            }
        }
        return seen.Count;
    }

    private void PruneExpired(DateTimeOffset now)
    {
        var accountExpiry = now.AddMinutes(-Math.Max(
            _options.AccountThrottleWindowMinutes,
            _options.AccountChallengeWindowMinutes));
        RemoveExpired(_accountFailures, accountExpiry);

        var ipExpiry = now.AddMinutes(-_options.IpThrottleWindowMinutes);
        RemoveExpired(_ipFailures, ipExpiry);
    }

    private static void RemoveExpired(
        Dictionary<string, FailureBucket> buckets,
        DateTimeOffset expiry)
    {
        List<string>? dead = null;
        foreach (var pair in buckets)
        {
            var bucket = pair.Value;
            while (bucket.Events.First != null && bucket.Events.First.Value.At < expiry)
            {
                bucket.Events.RemoveFirst();
            }
            if (bucket.Events.First == null)
            {
                // The failure window emptied: the account gets a clean slate,
                // including the escalation level and any stale deadline.
                (dead ??= new List<string>()).Add(pair.Key);
            }
        }
        if (dead != null)
        {
            foreach (var key in dead) buckets.Remove(key);
        }
    }

    private static void DropOldestBucket(Dictionary<string, FailureBucket> buckets)
    {
        string? oldest = null;
        var oldestTime = DateTimeOffset.MaxValue;
        foreach (var pair in buckets)
        {
            var first = pair.Value.Events.First?.Value.At ?? DateTimeOffset.MinValue;
            if (first < oldestTime)
            {
                oldestTime = first;
                oldest = pair.Key;
            }
        }
        if (oldest != null) buckets.Remove(oldest);
    }
}
