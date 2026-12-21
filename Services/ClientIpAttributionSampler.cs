// File: MathWorldAPI/Services/ClientIpAttributionSampler.cs
// Description: v004 — privacy-safe, bounded verification of client-IP
// attribution on the actual deployment.
//
// WHY THIS EXISTS: the per-IP rate limiters (including the login "auth"
// limiter and the adaptive policy's IP ledgers) key on
// HttpContext.Connection.RemoteIpAddress, which is correct only if forwarded
// headers are actually applied by the real proxy chain. A harness can replay
// simulated chains, but the production chain itself (Render's edge) cannot be
// observed from outside the deployment. If attribution silently collapsed —
// every client sharing one edge IP — per-IP limiting would degrade into one
// platform-wide bucket and the classroom collapse returns with no error and
// no crash to point at.
//
// WHAT THIS DOES: counts DISTINCT remote addresses seen on the login paths
// over a fixed window and logs ONE aggregate line — a count and a request
// total. Raw addresses, hashes, prefixes and any other representation are
// NEVER logged, stored beyond the window or exposed anywhere: this class has
// no endpoint, writes nothing to the database and returns nothing to clients.
// An operator reading the log can tell the two worlds apart without seeing a
// single personal datum:
//
//   healthy attribution  -> distinct-address count grows with traffic
//                           (dozens+ of addresses for a busy window)
//   collapsed attribution-> a very small count (1-3) regardless of volume
//
// BOUNDED RESOURCES: the set holds at most Capacity address strings (10,000
// — each entry a short string), is cleared on every flush, and when the cap
// is hit the count is reported as a lower bound instead of silently lying.
// With the default 15-minute window this costs a few kilobytes and one log
// line per window. Sampling can be disabled with
// TrustedProxy:AttributionSampleMinutes=0.
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace MathWorldAPI.Services;

public sealed class ClientIpAttributionSampler
{
    /// <summary>
    /// Login paths whose limiters depend on per-IP attribution. Recorded
    /// presence is derived from Connection.RemoteIpAddress only.
    /// </summary>
    private static readonly string[] WatchedPrefixes =
        { "/api/auth" };

    private const int Capacity = 10_000;
    private readonly object gate = new();
    private readonly HashSet<string> addresses = new(StringComparer.Ordinal);
    private DateTimeOffset windowStart = DateTimeOffset.UtcNow;
    private readonly TimeSpan window;
    private long requests;
    private bool capacityCapped;

    /// <summary>
    /// The window comes from TrustedProxy:AttributionSampleMinutes (clamped
    /// 0..1440; 0 disables sampling). <paramref name="windowOverride"/> is a
    /// test-only seam for the MathWorld.AuthPolicySmoke contract suite so the
    /// flush path can be driven deterministically without sleeping.
    /// </summary>
    public ClientIpAttributionSampler(
        IConfiguration configuration,
        TimeSpan? windowOverride = null)
    {
        var minutes = Math.Clamp(
            configuration.GetValue("TrustedProxy:AttributionSampleMinutes", 15),
            0, 1440);
        window = windowOverride ?? TimeSpan.FromMinutes(minutes);
        Enabled = minutes > 0;
    }

    /// <summary>False when sampling is disabled by configuration.</summary>
    public bool Enabled { get; }

    /// <summary>
    /// Called once per request. O(1), allocation-free for the hot path except
    /// the single address string already materialized by the pipeline.
    /// </summary>
    public void Record(HttpContext context)
    {
        if (!Enabled || context is null) return;
        var path = context.Request.Path.Value ?? string.Empty;
        var watched = false;
        foreach (var prefix in WatchedPrefixes)
        {
            if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                watched = true;
                break;
            }
        }
        if (!watched) return;

        lock (gate)
        {
            requests++;
            if (addresses.Count < Capacity)
            {
                addresses.Add(context.Connection.RemoteIpAddress?.ToString()
                    ?? "unattributed");
            }
            else
            {
                capacityCapped = true;
            }
            FlushIfWindowElapsed(DateTimeOffset.UtcNow);
        }
    }

    /// <summary>
    /// Internal flush seam (InternalsVisibleTo: MathWorld.AuthPolicySmoke).
    /// Idempotent inside the window; flushes at most once per elapsed window.
    /// </summary>
    internal void FlushForDiagnostics(DateTimeOffset now)
    {
        lock (gate)
        {
            FlushIfWindowElapsed(now);
        }
    }

    private void FlushIfWindowElapsed(DateTimeOffset now)
    {
        if (now - windowStart < window) return;
        var distinct = addresses.Count;
        var windowRequests = requests;
        var capped = capacityCapped;
        addresses.Clear();
        requests = 0;
        capacityCapped = false;
        windowStart = now;
        var scope = "distinct client addresses on login paths";
        Console.WriteLine(
            $"Client IP attribution sample (privacy-safe: counts only, raw " +
            $"addresses are never logged): {distinct} {scope} over the last " +
            $"window ({windowRequests} requests" +
            (capped ? ", sample cap reached — count is a LOWER bound" : "") +
            $"). Healthy per-IP attribution shows the distinct count growing " +
            $"with traffic; a count of 1-3 under real volume means per-IP " +
            $"attribution collapsed to a shared proxy address.");
    }
}
