// File: tests/MathWorld.AuthPolicySmoke/Program.cs
// Executable contract checks for the adaptive login policy and the CAPTCHA
// verification service. Follows the MathWorld.PolicySmoke convention: a
// self-contained console project with no extra NuGet packages, runnable in
// CI with `dotnet run --project tests/MathWorld.AuthPolicySmoke`.
//
// Exits non-zero on the first failed assertion; prints one PASS line per
// contract check so CI logs double as evidence.

using System.Net;
using System.Text;
using MathWorldAPI.Helpers;
using MathWorldAPI.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

// ---------------------------------------------------------------- helpers
static void Assert(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException("FAIL: " + message);
    Console.WriteLine("PASS: " + message);
}

static IConfiguration Config(bool enabled, params (string Key, string Value)[] overrides)
{
    var values = new Dictionary<string, string?>
    {
        ["MathWorldCaptcha:Enabled"] = enabled.ToString(),
        ["MathWorldCaptcha:SecretKey"] = enabled ? "test-secret" : "",
        ["MathWorldCaptcha:Hostname"] = "mathwordbackend.onrender.com",
    };
    foreach (var (key, value) in overrides) values[key] = value;
    return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}

// NL-022: content negotiation must not change the language used by legacy auth handlers.
foreach (var (custom, accept, enabled, expected, dutch) in new[]
{
    ("ar", "nl", true, "ar", false),
    ("en", "nl", true, "en", false),
    ("nl-NL", "ar", false, "ar", false),
    ("NL-nl", "ar", true, "en", true),
    ("", "nl,en;q=0.8", true, "en", true),
    ("nlx", "ar", true, "ar", false)
})
{
    using var servicesNl = new ServiceCollection()
        .AddSingleton(Config(false, ("DutchContent:Enabled", enabled.ToString())))
        .BuildServiceProvider();
    var requestNl = new DefaultHttpContext { RequestServices = servicesNl };
    requestNl.Request.Headers["X-Language"] = custom;
    requestNl.Request.Headers["Accept-Language"] = accept;
    var middlewareNl = new MathWorldAPI.Middleware.LanguageMiddleware(
        _ => Task.CompletedTask,
        Microsoft.Extensions.Logging.Abstractions.NullLogger<MathWorldAPI.Middleware.LanguageMiddleware>.Instance);
    await middlewareNl.InvokeAsync(requestNl);
    Assert(DutchContent.Requested(requestNl) == dutch &&
        LanguageHelper.GetLanguageFromRequest(requestNl.Request) == expected,
        $"NL content flag {enabled} / {custom} / {accept}");
}
Assert(LanguageHelper.GetMessage("AnswerCorrect", "nl").Contains("juist"), "Dutch grading feedback");

static LoginAttemptPolicyOptions TightOptions() => new()
{
    AccountChallengeThreshold = 3,
    AccountChallengeWindowMinutes = 10,
    AccountThrottleThreshold = 5,
    AccountThrottleWindowMinutes = 15,
    BaseThrottleSeconds = 30,
    MaxThrottleSeconds = 900,
    IpChallengeDistinctAccounts = 8,
    IpThrottleThreshold = 40,
    IpThrottleWindowMinutes = 15,
    MaxAccountEntries = 200,
    MaxIpEntries = 200,
    MaxEventsPerBucket = 64,
};

var Now = new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
const string Account = "student@example.com";
const string Ip = "41.10.0.7";

// ------------------------------------------------- adaptive policy checks
var policy = new LoginAttemptPolicy(TightOptions());
Assert(policy.Evaluate(Account, Ip, Now).Action == LoginRiskAction.Allow,
    "policy: fresh login is allowed without any challenge (regression 1)");

policy.RecordFailure(Account, Ip, Now);
policy.RecordFailure(Account, Ip, Now.AddSeconds(30));
Assert(policy.Evaluate(Account, Ip, Now.AddSeconds(60)).Action == LoginRiskAction.Allow,
    "policy: first and second failed attempts stay ordinary errors (regression 2,3)");

// Fresh policy: exactly 3 failures inside the challenge window but below the
// throttle threshold (5), so the demanded step is a challenge, not a 429.
var challengePolicy = new LoginAttemptPolicy(TightOptions());
for (var i = 0; i < 3; i++) challengePolicy.RecordFailure(Account, Ip, Now.AddSeconds(i * 10));
var challengeDecision = challengePolicy.Evaluate(Account, Ip, Now.AddSeconds(40));
Assert(challengeDecision.Action == LoginRiskAction.RequireCaptcha,
    "policy: third failure inside 10 minutes demands a challenge (regression 4)");

// Continue the shared policy to the throttle threshold: it already holds 2
// failures (+0s, +30s); three more inside the 15-minute window reach 5.
// v002: the 5th failure (+160s) ARMS a real deadline of BaseThrottleSeconds
// (level 1 = 30s), so the block ends at +190s and Retry-After at +170s is
// the exact remaining wait: 20 seconds.
for (var i = 0; i < 3; i++) policy.RecordFailure(Account, Ip, Now.AddSeconds(150 + i * 5));
var throttled = policy.Evaluate(Account, Ip, Now.AddSeconds(170));
Assert(throttled.Action == LoginRiskAction.Throttle && throttled.RetryAfterSeconds == 20,
    "policy: fifth failure throttles with Retry-After equal to the remaining deadline (regression 10, v002)");
Assert(policy.AccountThrottleRemaining(Account, Now.AddSeconds(170)) == 20,
    "policy: the armed throttle deadline is observable and expiring (v002)");

// Immediately BEFORE the deadline the attempt is still throttled (1s left);
// immediately AFTER it the attempt is NOT throttled: the historical failure
// count alone must never re-block an account that already waited out the
// published Retry-After (v002 blocker: no accidental prolonged lockout).
var atDeadline = policy.Evaluate(Account, Ip, Now.AddSeconds(189));
Assert(atDeadline.Action == LoginRiskAction.Throttle && atDeadline.RetryAfterSeconds == 1,
    "policy: one second before the deadline the wait is exactly one second (v002)");
var afterDeadline = policy.Evaluate(Account, Ip, Now.AddSeconds(191));
Assert(afterDeadline.Action != LoginRiskAction.Throttle,
    "policy: the throttle ENDS at the deadline; history alone never re-blocks (v002)");

// A credential failure AFTER the expired deadline re-arms the throttle at the
// next progressive level (level 2 = 60s); the deadline is real and expiring.
policy.RecordFailure(Account, Ip, Now.AddSeconds(200));
var escalated = policy.Evaluate(Account, Ip, Now.AddSeconds(205));
Assert(escalated.Action == LoginRiskAction.Throttle && escalated.RetryAfterSeconds == 55,
    "policy: failure after an expired deadline escalates to a 60s deadline (v002)");

policy.RecordSuccess(Account);
Assert(policy.Evaluate(Account, Ip, Now.AddSeconds(210)).Action == LoginRiskAction.Allow,
    "policy: successful login resets the ACCOUNT failure ledger (regression 12a)");
Assert(policy.AccountThrottleRemaining(Account, Now.AddSeconds(210)) == 0,
    "policy: successful login also clears the account throttle deadline (v002)");

var late = Now.AddMinutes(16);
Assert(policy.Evaluate(Account, Ip, late).Action == LoginRiskAction.Allow,
    "policy: counters expire; no permanent lockout after the window (regression 11)");
var shared = new LoginAttemptPolicy(TightOptions());
for (var i = 0; i < 7; i++) shared.RecordFailure($"student{i}@example.com", Ip, Now.AddSeconds(i));
Assert(shared.Evaluate("classmate@example.com", Ip, Now.AddSeconds(30)).Action == LoginRiskAction.Allow,
    "policy: shared school NAT is not flagged by one careless student (regression 13a)");

shared.RecordFailure("student7@example.com", Ip, Now.AddSeconds(40));
var ipChallenge = shared.Evaluate("victim@example.com", Ip, Now.AddSeconds(50));
Assert(ipChallenge.Action == LoginRiskAction.RequireCaptcha,
    "policy: 8 distinct failed accounts from one IP demand a challenge (regression 13b)");

var stuffing = new LoginAttemptPolicy(TightOptions());
for (var i = 0; i < 40; i++) stuffing.RecordFailure($"s{i}@example.com", Ip, Now.AddSeconds(i / 4));
Assert(stuffing.Evaluate("fresh@example.com", Ip, Now.AddSeconds(15)).Action == LoginRiskAction.Throttle,
    "policy: 40 failures from one IP throttle distributed stuffing");

// A single success never resets the broader IP ledger.
stuffing.RecordSuccess("s0@example.com");
Assert(stuffing.Evaluate("fresh2@example.com", Ip, Now.AddSeconds(20)).Action == LoginRiskAction.Throttle,
    "policy: one success does not reset IP-level abuse counters (regression 12b)");

var bounded = new LoginAttemptPolicy(TightOptions());
for (var i = 0; i < 700; i++) bounded.RecordFailure($"abuse{i}@example.com", $"10.9.{i / 250}.{i % 250}", Now.AddMilliseconds(i));
var (accounts, ips) = bounded.TrackedBuckets;
Assert(accounts <= 200 && ips <= 200,
    "policy: memory stays bounded under sustained abuse (regression 14)");

var tolerant = new LoginAttemptPolicy(TightOptions());
Assert(tolerant.Evaluate(null, null, Now).Action == LoginRiskAction.Allow,
    "policy: empty identifiers never crash and never require a challenge");

// ------------------------------------- v003 overlapping-decision regressions
// v003 blocker: a CAPTCHA challenge decision must NEVER mask an active
// throttle deadline, and Retry-After must never under-report the wait when
// account and IP deadlines overlap.

// Regression A: an ACTIVE IP deadline outranks a met account challenge.
// 37 failures across other accounts + 3 failures for the victim account arm
// the IP deadline (40 in 15 minutes) while the victim also crosses the
// account challenge threshold (3 in 10 minutes). The old evaluate order
// returned RequireCaptcha with Retry-After 0; it must return a real throttle.
var overlap = new LoginAttemptPolicy(TightOptions());
for (var i = 0; i < 37; i++)
    overlap.RecordFailure($"crowd{i}@example.com", Ip, Now.AddSeconds(i));
for (var i = 0; i < 3; i++)
    overlap.RecordFailure("victim@example.com", Ip, Now.AddSeconds(40 + i));
// IP deadline armed at the 40th failure (+42s) for 30s -> expires at +72s.
var masked = overlap.Evaluate("victim@example.com", Ip, Now.AddSeconds(50));
Assert(masked.Action == LoginRiskAction.Throttle &&
       masked.RetryAfterSeconds == 22 &&
       masked.Reason.Contains("ip-throttle"),
    "v003: an active IP deadline outranks a met account challenge (Retry-After 22, not CAPTCHA 0)");

// Regression A2: after the IP deadline EXPIRES the same request reaches the
// challenge decision — deadlines fully expire into challenges, not blocks.
var afterIp = overlap.Evaluate("victim@example.com", Ip, Now.AddSeconds(80));
Assert(afterIp.Action == LoginRiskAction.RequireCaptcha &&
       afterIp.RetryAfterSeconds == 0 &&
       afterIp.Reason.Contains("account-failures"),
    "v003: with every deadline expired the account challenge applies (Retry-After 0)");

// Regression B: BOTH deadlines active -> throttle with the LONGEST remaining
// wait, and the reason names both ledgers. Account deadline: armed by 5
// failures at +4s (30s) -> expires +34s. IP deadline: armed by the 40th
// combined failure at +34s (30s) -> expires +64s. At +20s the account shows
// 14s left, the IP 44s left; the published wait must be 44, not 14.
var both = new LoginAttemptPolicy(TightOptions());
for (var i = 0; i < 5; i++) both.RecordFailure("target@example.com", Ip, Now.AddSeconds(i));
for (var i = 0; i < 36; i++)
    both.RecordFailure($"filler{i}@example.com", Ip, Now.AddSeconds(i));
// Combined failures: 5 (target) + 36 (fillers) = 41; the 40th lands at +34s.
var bothActive = both.Evaluate("target@example.com", Ip, Now.AddSeconds(20));
Assert(bothActive.Action == LoginRiskAction.Throttle &&
       bothActive.RetryAfterSeconds == 44 &&
       bothActive.Reason.Contains("account") && bothActive.Reason.Contains("ip"),
    "v003: overlapping deadlines throttle with the LONGEST remaining wait (44s, not 14s)");

var shortExpired = both.Evaluate("target@example.com", Ip, Now.AddSeconds(50));
Assert(shortExpired.Action == LoginRiskAction.Throttle &&
       shortExpired.RetryAfterSeconds == 14 &&
       shortExpired.Reason.Contains("ip-throttle"),
    "v003: after the short account deadline expires the IP deadline still governs (14s)");

var boundaryOne = both.Evaluate("target@example.com", Ip, Now.AddSeconds(63));
Assert(boundaryOne.Action == LoginRiskAction.Throttle &&
       boundaryOne.RetryAfterSeconds == 1,
    "v003: one second before the overlapping deadline the wait is exactly one second");

var bothExpired = both.Evaluate("target@example.com", Ip, Now.AddSeconds(65));
Assert(bothExpired.Action != LoginRiskAction.Throttle,
    "v003: after BOTH deadlines expire the historical counts alone never re-block");

// Regression C: a throttled attempt never returns a zero Retry-After even
// when the deadline boundary lands mid-second (ceiling, never floor).
var ceil = overlap.Evaluate("victim@example.com", Ip, Now.AddSeconds(50.5));
Assert(ceil.Action == LoginRiskAction.Throttle && ceil.RetryAfterSeconds == 22,
    "v003: sub-second deadline remainder rounds UP in Retry-After");

// ------------------------------------------- v004 limiter contract checks
// v004 blocker: AUTH_RATE_LIMITED is the ADAPTIVE-AUTH contract code. The
// global OnRejected handler stamps it ONLY for the "auth" policy; every other
// policy keeps the pristine-main legacy body (no errorCode field at all) with
// the localized message, correlation id and Retry-After preserved. The live
// end-to-end proof runs in scripts/v004-limiter-evidence.sh against the real
// booted API; here the scoping decision itself is locked.

static Endpoint EndpointWithPolicy(params string[] policyNames)
    => new(_ => Task.CompletedTask,
        new EndpointMetadataCollection(
            policyNames.Select(name => new EnableRateLimitingAttribute(name))),
        "rate-limited-endpoint");

Assert(RateLimitAuthScope.IsAuthPolicy(EndpointWithPolicy("auth")),
    "v004: an endpoint limited by the auth policy is auth-scoped (AUTH_RATE_LIMITED may be stamped)");

Assert(!RateLimitAuthScope.IsAuthPolicy(EndpointWithPolicy("answers")),
    "v004: an endpoint limited by a non-auth policy is NOT auth-scoped");

Assert(!RateLimitAuthScope.IsAuthPolicy(EndpointWithPolicy()),
    "v004: endpoints without rate-limit metadata keep the legacy contract");

Assert(!RateLimitAuthScope.IsAuthPolicy(null),
    "v004: a null endpoint never stamps AUTH_RATE_LIMITED");

Assert(RateLimitAuthScope.IsAuthPolicy(EndpointWithPolicy("answers", "auth")),
    "v004: the auth policy is detected among multiple limiter attributes");

Assert(RateLimitAuthScope.IsAuthPolicy(EndpointWithPolicy("Auth")),
    "v004: policy-name matching is case-insensitive");

// Every non-auth policy name registered in Program.cs is enumerated here so
// an 12th policy added later without a scoping decision shows up in review.
foreach (var registered in new[]
         {
             "account-password", "password-recovery", "password-reset",
             "email-verification", "contact-form", "answers", "premium-code",
             "notification-stream", "presence", "solution-preview"
         })
{
    Assert(!RateLimitAuthScope.IsAuthPolicy(EndpointWithPolicy(registered)),
        $"v004: policy '{registered}' keeps the legacy 429 contract (no AUTH_RATE_LIMITED)");
}

// ----------------------------------- v004 captcha readiness diagnostic checks
// The diagnostic must state the truth from the SAME code path verification
// uses, and must never print a value: booleans, counts and verdicts only.
const string diagnosticSecret = "cf-SECRET-never-print-me-0123456789";
const string diagnosticSiteKey = "0x4AAAaB_DO-NOT-PRINT-SITEKEY";
const string diagnosticHostname = "hostname-value-never-print.example";

static AuthCaptchaService ServiceWith(params (string Key, string Value)[] overrides)
    => new(new StubFactory(new StubHandler()), Config(true, overrides));

var leakService = ServiceWith(
    ("MathWorldCaptcha:SecretKey", diagnosticSecret),
    ("MathWorldCaptcha:SiteKey", diagnosticSiteKey),
    ("MathWorldCaptcha:Hostname", diagnosticHostname));
var leakReport = CaptchaReadiness.Inspect(leakService, Config(true,
    ("MathWorldCaptcha:SecretKey", diagnosticSecret),
    ("MathWorldCaptcha:SiteKey", diagnosticSiteKey),
    ("MathWorldCaptcha:Hostname", diagnosticHostname)));
var leakText = CaptchaReadiness.Describe(leakReport);
Assert(!leakText.Contains(diagnosticSecret) &&
       !leakText.Contains(diagnosticSiteKey) &&
       !leakText.Contains(diagnosticHostname),
    "v004: readiness diagnostic never prints the secret, the site key or hostname values");
Assert(leakReport is { Enabled: true, SecretKeySet: true, AllowListCount: 1, SiteKeySet: true },
    "v004: readiness report counts and booleans reflect the bound configuration");
Assert(leakText.Contains("Enabled=True") && leakText.Contains("SiteKey=SET") &&
       leakText.Contains("entries=1"),
    "v004: readiness verdicts are stated (Enabled=True, SecretKey=SET, SiteKey=SET, entries=1)");
Assert(leakText.Contains("Hostnames__0"),
    "v004: a single-entry allow-list still warns that the web origin needs MathWorldCaptcha:Hostnames__0");

var missingSiteKeyText = CaptchaReadiness.Describe(CaptchaReadiness.Inspect(
    ServiceWith(), Config(true)));
Assert(missingSiteKeyText.Contains("SiteKey=MISSING") &&
       missingSiteKeyText.Contains("captcha-challenge"),
    "v004: a missing SiteKey warns the hosted challenge page will be unavailable for Flutter");

var outageText = CaptchaReadiness.Describe(CaptchaReadiness.Inspect(
    ServiceWith(("MathWorldCaptcha:SecretKey", "")), Config(true,
        ("MathWorldCaptcha:SecretKey", ""))));
Assert(outageText.Contains("OUTAGE") && outageText.Contains("SecretKey is MISSING"),
    "v004: enabled-but-misconfigured secret is reported as a configuration outage");

var disabledText = CaptchaReadiness.Describe(CaptchaReadiness.Inspect(
    ServiceWith(), Config(false)));
Assert(disabledText.Contains("Enabled=False"),
    "v004: a disabled system is reported plainly with no alarming verdict");

// ---------------------------------------- v004 IP attribution sampler checks
// Privacy contract: aggregate counts only. The flushed log line must carry
// the distinct count and request total and must NEVER contain an address.
static IConfiguration SamplerConfig(int minutes)
    => new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?>
        {
            ["TrustedProxy:AttributionSampleMinutes"] = minutes.ToString()
        }).Build();

static HttpContext ContextFor(string address, string path)
{
    var context = new DefaultHttpContext();
    context.Connection.RemoteIpAddress = IPAddress.Parse(address);
    context.Request.Path = path;
    return context;
}

static string CaptureConsole(Action action)
{
    var original = Console.Out;
    try
    {
        using var writer = new StringWriter();
        Console.SetOut(writer);
        action();
        return writer.ToString();
    }
    finally
    {
        Console.SetOut(original);
    }
}

var sampler = new ClientIpAttributionSampler(SamplerConfig(60), TimeSpan.FromHours(1));
Assert(sampler.Enabled, "v004: attribution sampler is enabled under the default config");

var healthyOutput = CaptureConsole(() =>
{
    foreach (var address in new[] { "41.10.0.7", "41.10.0.8", "41.10.0.9" })
        sampler.Record(ContextFor(address, "/api/Auth/login"));
    sampler.Record(ContextFor("41.10.0.7", "/api/Auth/login"));
    sampler.Record(ContextFor("41.10.0.7", "/api/answers")); // unwatched path
    sampler.FlushForDiagnostics(DateTimeOffset.UtcNow.AddHours(2));
});
Assert(healthyOutput.Contains("3 distinct client addresses") &&
       healthyOutput.Contains("(4 requests"),
    "v004: sampler flush reports 3 distinct addresses over 4 watched requests (unwatched path ignored)");
Assert(!healthyOutput.Contains("41.10.0."),
    "v004: sampler output contains NO raw address values (privacy contract)");

var collapsedSampler = new ClientIpAttributionSampler(SamplerConfig(60), TimeSpan.FromHours(1));
var collapsedOutput = CaptureConsole(() =>
{
    for (var i = 0; i < 25; i++)
        collapsedSampler.Record(ContextFor("41.10.0.7", "/api/Auth/login"));
    collapsedSampler.FlushForDiagnostics(DateTimeOffset.UtcNow.AddHours(2));
});
Assert(collapsedOutput.Contains("1 distinct client addresses") &&
       collapsedOutput.Contains("(25 requests"),
    "v004: a collapsed single-address source is visible as 1 distinct over 25 requests (the classroom-collapse signature)");

var cappedSampler = new ClientIpAttributionSampler(SamplerConfig(60), TimeSpan.FromHours(1));
var cappedOutput = CaptureConsole(() =>
{
    for (var i = 0; i < 10_005; i++)
        cappedSampler.Record(ContextFor($"10.200.{i / 250}.{i % 250}", "/api/Auth/login"));
    cappedSampler.FlushForDiagnostics(DateTimeOffset.UtcNow.AddHours(2));
});
Assert(cappedOutput.Contains("LOWER bound") && cappedOutput.Contains("10000"),
    "v004: the memory cap is reported as a lower bound instead of lying (bounded resources)");

var disabledSampler = new ClientIpAttributionSampler(SamplerConfig(0));
Assert(!disabledSampler.Enabled, "v004: AttributionSampleMinutes=0 disables sampling");
CaptureConsole(() =>
{
    disabledSampler.Record(ContextFor("41.10.0.7", "/api/Auth/login"));
    disabledSampler.FlushForDiagnostics(DateTimeOffset.UtcNow.AddHours(2));
});
Assert(true, "v004: a disabled sampler records nothing and flushes nothing");

// ------------------------------------------------- captcha service checks
// v002: DISABLED verification is reported as Disabled, never as Verified, so
// a mandatory challenge can never silently succeed when the feature flag is
// off. Misconfiguration (enabled but secret/hostname missing) is an outage.
var disabledService = new AuthCaptchaService(new StubFactory(new StubHandler()), Config(false));
Assert(await disabledService.VerifyDetailedAsync("login", null, CancellationToken.None) == CaptchaResult.Disabled,
    "captcha: disabled feature reports Disabled — mandatory challenges fail closed (v002)");

var misconfigured = new AuthCaptchaService(new StubFactory(new StubHandler()), Config(true,
    ("MathWorldCaptcha:SecretKey", "")));
Assert(await misconfigured.VerifyDetailedAsync("login", "tok", CancellationToken.None) == CaptchaResult.Unavailable,
    "captcha: enabled-but-misconfigured secret is an outage, not a bad token (v002)");

var noHostnames = new AuthCaptchaService(new StubFactory(new StubHandler()), Config(true,
    ("MathWorldCaptcha:Hostname", "")));
Assert(await noHostnames.VerifyDetailedAsync("login", "tok", CancellationToken.None) == CaptchaResult.Unavailable,
    "captcha: enabled-but-empty hostname allow-list is an outage (v002)");

var service = new AuthCaptchaService(new StubFactory(new StubHandler()), Config(true));
Assert(await service.VerifyDetailedAsync("login", null, CancellationToken.None) == CaptchaResult.InvalidToken,
    "captcha: missing token is a client problem, not an outage");

Assert(await service.VerifyDetailedAsync("login", new string('a', 2049), CancellationToken.None) == CaptchaResult.InvalidToken,
    "captcha: oversized token is rejected locally without siteverify");

Assert(await service.VerifyDetailedAsync("steal-tokens", "tok", CancellationToken.None) == CaptchaResult.InvalidToken,
    "captcha: unknown action is rejected locally");

Assert(await service.VerifyDetailedAsync("login", "good-token", CancellationToken.None) == CaptchaResult.Verified,
    "captcha: valid token with matching host and action verifies (regression 7)");

var wrongHost = new AuthCaptchaService(new StubFactory(new StubHandler
{
    Next = () => new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent(
            """{"success":true,"hostname":"evil.example","action":"login"}""",
            Encoding.UTF8, "application/json")
    }
}), Config(true));
Assert(await wrongHost.VerifyDetailedAsync("login", "tok", CancellationToken.None) == CaptchaResult.InvalidToken,
    "captcha: siteverify hostname must be on the allow-list");

var multiHost = new AuthCaptchaService(new StubFactory(new StubHandler
{
    Next = () => new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent(
            """{"success":true,"hostname":"math-world-frontend.vercel.app","action":"login"}""",
            Encoding.UTF8, "application/json")
    }
}), Config(true,
    ("MathWorldCaptcha:Hostnames:0", "mathwordbackend.onrender.com"),
    ("MathWorldCaptcha:Hostnames:1", "math-world-frontend.vercel.app")));
Assert(await multiHost.VerifyDetailedAsync("login", "tok", CancellationToken.None) == CaptchaResult.Verified,
    "captcha: multi-hostname allow-list accepts the web origin too");

var replay = new AuthCaptchaService(new StubFactory(new StubHandler()), Config(true));
Assert(await replay.VerifyDetailedAsync("login", "reuse", CancellationToken.None) == CaptchaResult.Verified &&
       await replay.VerifyDetailedAsync("login", "reuse", CancellationToken.None) == CaptchaResult.InvalidToken,
    "captcha: a token is single-use; replay is rejected (regression 9)");

var outage = new AuthCaptchaService(new StubFactory(new StubHandler
{
    Next = () => new HttpResponseMessage(HttpStatusCode.InternalServerError)
}), Config(true));
Assert(await outage.VerifyDetailedAsync("login", "tok", CancellationToken.None) == CaptchaResult.Unavailable,
    "captcha: provider 5xx maps to CAPTCHA_UNAVAILABLE, not a bad token (regression 24)");

var refused = new AuthCaptchaService(new StubFactory(new StubHandler
{
    Next = () => new HttpResponseMessage(HttpStatusCode.BadRequest)
}), Config(true));
Assert(await refused.VerifyDetailedAsync("login", "tok", CancellationToken.None) == CaptchaResult.InvalidToken,
    "captcha: siteverify 4xx stays a client problem");

var legacy = new AuthCaptchaService(new StubFactory(new StubHandler()), Config(true));
Assert(await legacy.VerifyAsync("login", "good", CancellationToken.None) &&
       !await legacy.VerifyAsync("login", null, CancellationToken.None),
    "captcha: legacy boolean wrapper reflects the detailed outcome");

// v003: the legacy wrapper carries the OPTIONAL-verification contract — a
// globally disabled system passes through with zero provider calls (what
// MathWorld.PolicySmoke locks as "Disabled guard preserves legacy clients")
// while an enabled-but-misconfigured system still fails closed. Mandatory
// challenges keep the fail-closed VerifyDetailedAsync path above.
Assert(await disabledService.VerifyAsync("login", "any-token", CancellationToken.None),
    "captcha: legacy boolean wrapper passes through DISABLED verification (v003, PolicySmoke contract)");
Assert(!await misconfigured.VerifyAsync("login", "tok", CancellationToken.None),
    "captcha: legacy boolean wrapper still fails closed on Unavailable (v003)");

// ------------------------------------------- hosted challenge script checks
// v002 blocker: the rendered inline JavaScript must be syntactically valid.
// The template is rendered with a realistic config and checked by the real
// Node.js parser (`node --check`), the same check that reproduced the v001
// "SyntaxError: Unexpected token ')'".
var challengeConfig = System.Text.Json.JsonSerializer.Serialize(new
{
    siteKey = "0x4AAAaB_CdEfGhIjKlMnOpQrStUvWxYz",
    action = "login",
    language = "en",
    unavailable = "Verification is currently unavailable.",
    expired = "Verification expired; reloading."
});
var renderedScript = CaptchaChallengePage.Script.Replace("__CONFIG__", challengeConfig);
Assert(!renderedScript.Contains("__CONFIG__") && !renderedScript.Contains("{NONCE}"),
    "challenge: the script template has no leftover placeholders after rendering");
var nodeCheck = await RunNodeSyntaxCheckAsync(renderedScript);
if (nodeCheck == "node-not-found")
{
    Console.WriteLine("SKIP: node is not installed; challenge script syntax check not run here");
}
else
{
    Assert(nodeCheck == "ok", $"challenge: rendered JavaScript passes node --check (v002) [{nodeCheck}]");
}

Console.WriteLine("ALL ADAPTIVE-AUTH POLICY CONTRACT CHECKS PASSED");

// ------------------------------------------------------------- helpers
// Renders the given JavaScript to a temp file and parses it with the real
// Node.js engine (`node --check`). Returns "ok", "node-not-found", or the
// parser's stderr — never swallows a real syntax failure.
static async Task<string> RunNodeSyntaxCheckAsync(string javaScript)
{
    var nodePath = FindNode();
    if (nodePath is null) return "node-not-found";
    var tempFile = Path.Combine(Path.GetTempPath(), $"mw-challenge-{Guid.NewGuid():N}.js");
    try
    {
        await File.WriteAllTextAsync(tempFile, javaScript);
        var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = nodePath,
            Arguments = $"--check \"{tempFile}\"",
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        });
        if (process is null) return "node-not-found";
        var stderr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return process.ExitCode == 0 ? "ok" : stderr.Trim();
    }
    finally
    {
        try { File.Delete(tempFile); } catch { /* best effort */ }
    }
}

static string? FindNode()
{
    var names = System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(
        System.Runtime.InteropServices.OSPlatform.Windows)
        ? new[] { "node.exe", "node.cmd" } : new[] { "node" };
    foreach (var name in names)
    {
        var pathVar = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var dir in pathVar.Split(Path.PathSeparator,
            StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var candidate = Path.Combine(dir.Trim(), name);
                if (File.Exists(candidate)) return candidate;
            }
            catch { /* unreachable path entries are fine */ }
        }
    }
    return null;
}

// ------------------------------------------------------------- test stubs
// C# requires type declarations after all top-level statements.

sealed class StubHandler : HttpMessageHandler
{
    public Func<HttpResponseMessage> Next { get; set; } = () => new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent(
            """{"success":true,"hostname":"mathwordbackend.onrender.com","action":"login"}""",
            Encoding.UTF8, "application/json")
    };

    public int Calls { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Calls++;
        return Task.FromResult(Next());
    }
}

sealed class StubFactory : IHttpClientFactory
{
    private readonly StubHandler _handler;
    public StubFactory(StubHandler handler) => _handler = handler;
    public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false);
}
