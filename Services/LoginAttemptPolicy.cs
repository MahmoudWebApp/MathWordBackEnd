// File: MathWorldAPI/Services/LoginAttemptPolicy.cs
// Description: Server-controlled adaptive login risk policy.
//
// Owns the decision "does THIS login attempt need an additional security
// challenge or temporary throttle?" using bounded, expiring, in-memory
// counters. The decision never depends on client-supplied platform
// identifiers, headers or tokens: only on the normalized account identifier
// and the connection client IP (trusted via ForwardedHeaders on Render).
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
    private readonly Dictionary<string, LinkedList<FailureEvent>> _accountFailures =
        new(StringComparer.Ordinal);
    private readonly Dictionary<string, LinkedList<FailureEvent>> _ipFailures =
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
    public LoginRiskDecision Evaluate(string? normalizedAccount, string? clientIp, DateTimeOffset now)
    {
        lock (_gate)
        {
            PruneExpired(now);

            // 1. Account-level throttle wins first: a throttled account never
            //    reaches BCrypt, which also blunts online password guessing cost.
            if (!string.IsNullOrWhiteSpace(normalizedAccount) &&
                _accountFailures.TryGetValue(normalizedAccount, out var accountEvents))
            {
                var throttleFrom = now.AddMinutes(-_options.AccountThrottleWindowMinutes);
                var throttleFailures = CountSince(accountEvents, throttleFrom);
                if (throttleFailures >= _options.AccountThrottleThreshold)
                {
                    var seconds = ProgressiveDelay(throttleFailures - _options.AccountThrottleThreshold);
                    return new LoginRiskDecision(
                        LoginRiskAction.Throttle,
                        seconds,
                        $"account-throttle:{throttleFailures}");
                }

                var challengeFrom = now.AddMinutes(-_options.AccountChallengeWindowMinutes);
                var challengeFailures = CountSince(accountEvents, challengeFrom);
                if (challengeFailures >= _options.AccountChallengeThreshold)
                {
                    return new LoginRiskDecision(
                        LoginRiskAction.RequireCaptcha,
                        0,
                        $"account-failures:{challengeFailures}");
                }
            }

            if (!string.IsNullOrWhiteSpace(clientIp) &&
                _ipFailures.TryGetValue(clientIp, out var ipEvents))
            {
                var ipThrottleFrom = now.AddMinutes(-_options.IpThrottleWindowMinutes);
                var ipFailures = CountSince(ipEvents, ipThrottleFrom);
                if (ipFailures >= _options.IpThrottleThreshold)
                {
                    return new LoginRiskDecision(
                        LoginRiskAction.Throttle,
                        Math.Min(_options.MaxThrottleSeconds, _options.BaseThrottleSeconds * 4),
                        $"ip-failures:{ipFailures}");
                }

                // Distributed guessing: many DIFFERENT accounts failing from one
                // network. A challenge (not a block) keeps shared school networks
                // usable while raising the attacker's cost.
                var distinctFrom = now.AddMinutes(-_options.IpThrottleWindowMinutes);
                var distinct = CountDistinctAccounts(ipEvents, distinctFrom);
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
    /// </summary>
    public void RecordFailure(string? normalizedAccount, string? clientIp, DateTimeOffset now)
    {
        lock (_gate)
        {
            PruneExpired(now);

            if (!string.IsNullOrWhiteSpace(normalizedAccount))
            {
                if (!_accountFailures.TryGetValue(normalizedAccount, out var events))
                {
                    if (_accountFailures.Count >= _options.MaxAccountEntries)
                    {
                        DropOldestBucket(_accountFailures);
                    }
                    events = new LinkedList<FailureEvent>();
                    _accountFailures[normalizedAccount] = events;
                }
                events.AddLast(new FailureEvent(now, normalizedAccount));
                while (events.Count > _options.MaxEventsPerBucket)
                {
                    events.RemoveFirst();
                }
            }

            if (!string.IsNullOrWhiteSpace(clientIp))
            {
                var accountKey = normalizedAccount ?? string.Empty;
                if (!_ipFailures.TryGetValue(clientIp, out var ipEvents))
                {
                    if (_ipFailures.Count >= _options.MaxIpEntries)
                    {
                        DropOldestBucket(_ipFailures);
                    }
                    ipEvents = new LinkedList<FailureEvent>();
                    _ipFailures[clientIp] = ipEvents;
                }
                ipEvents.AddLast(new FailureEvent(now, accountKey));
                while (ipEvents.Count > _options.MaxEventsPerBucket)
                {
                    ipEvents.RemoveFirst();
                }
            }
        }
    }

    /// <summary>
    /// Clears ONLY the failed-account history for one successful credential
    /// match. IP-level counters are intentionally kept: a single success must
    /// never reset broader abuse detection (credential-stuffing victims stay
    /// protected even after one lucky guess).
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

    private int ProgressiveDelay(int extraFailures)
    {
        // Attempt 6 waits BaseThrottleSeconds, attempt 7 doubles, and so on,
        // capped at MaxThrottleSeconds. Kept well under the account window so
        // throttling ends before counters expire.
        var shift = Math.Clamp(extraFailures, 0, 5);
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
        Dictionary<string, LinkedList<FailureEvent>> buckets,
        DateTimeOffset expiry)
    {
        List<string>? dead = null;
        foreach (var pair in buckets)
        {
            var events = pair.Value;
            while (events.First != null && events.First.Value.At < expiry)
            {
                events.RemoveFirst();
            }
            if (events.First == null)
            {
                (dead ??= new List<string>()).Add(pair.Key);
            }
        }
        if (dead != null)
        {
            foreach (var key in dead) buckets.Remove(key);
        }
    }

    private static void DropOldestBucket(Dictionary<string, LinkedList<FailureEvent>> buckets)
    {
        string? oldest = null;
        var oldestTime = DateTimeOffset.MaxValue;
        foreach (var pair in buckets)
        {
            var first = pair.Value.First?.Value.At ?? DateTimeOffset.MinValue;
            if (first < oldestTime)
            {
                oldestTime = first;
                oldest = pair.Key;
            }
        }
        if (oldest != null) buckets.Remove(oldest);
    }
}
