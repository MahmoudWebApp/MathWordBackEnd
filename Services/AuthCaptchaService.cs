using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MathWorldAPI.Services;

/// <summary>
/// Outcome of one Cloudflare Turnstile verification attempt. The distinction
/// between a client problem and a provider outage lets the API answer with
/// CAPTCHA_INVALID / CAPTCHA_REQUIRED instead of blaming the student when
/// Cloudflare is unreachable.
/// </summary>
public enum CaptchaResult
{
    /// <summary>The token passed siteverify, or CAPTCHA is disabled globally.</summary>
    Verified,

    /// <summary>The token is missing, malformed, reused, expired, wrong host or wrong action.</summary>
    InvalidToken,

    /// <summary>Cloudflare could not be reached or returned an unexpected answer. Login must not proceed.</summary>
    Unavailable
}

// Off by default until both clients support the same challenge contract.
// Never select enforcement based on client headers, platform or user identity:
// the adaptive policy in LoginAttemptPolicy owns that decision.
public sealed class AuthCaptchaService(IHttpClientFactory clients, IConfiguration config)
{
    public const string Header = "X-MathWorld-Captcha";
    public const string ChallengePath = "/captcha-challenge";
    private const string Endpoint = "https://challenges.cloudflare.com/turnstile/v0/siteverify";
    private readonly object gate = new();
    private readonly Dictionary<string, DateTimeOffset> used = new(StringComparer.Ordinal);

    /// <summary>Public site key for the backend-hosted challenge page. Empty = page unavailable.</summary>
    public string SiteKey => config["MathWorldCaptcha:SiteKey"]?.Trim() ?? string.Empty;

    private string[] AllowedHostnames()
    {
        // Multi-hostname allow-list: the web widget renders on the frontend host,
        // the mobile WebView renders on this API host. A single legacy Hostname
        // setting keeps old deployments working unchanged.
        var many = config.GetSection("MathWorldCaptcha:Hostnames").GetChildren()
            .Select(x => x.Value?.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!)
            .ToArray();
        var one = config["MathWorldCaptcha:Hostname"]?.Trim();
        if (!string.IsNullOrWhiteSpace(one) && !many.Contains(one, StringComparer.OrdinalIgnoreCase))
        {
            many = many.Append(one).ToArray();
        }
        return many;
    }

    /// <summary>Backward-compatible boolean wrapper used by simple call sites.</summary>
    public Task<bool> VerifyAsync(string action, string? token, CancellationToken ct)
        => VerifyDetailedAsync(action, token, ct).ContinueWith(t => t.Result == CaptchaResult.Verified, ct);

    public async Task<CaptchaResult> VerifyDetailedAsync(string action, string? token, CancellationToken ct)
    {
        if (!config.GetValue<bool>("MathWorldCaptcha:Enabled")) return CaptchaResult.Verified;
        var secret = config["MathWorldCaptcha:SecretKey"];
        var hostnames = AllowedHostnames();
        if (string.IsNullOrWhiteSpace(secret) || hostnames.Length == 0 ||
            string.IsNullOrWhiteSpace(token) || token.Length > 2048) return CaptchaResult.InvalidToken;
        if (action is not ("login" or "register" or "forgot-password" or "reset-password")) return CaptchaResult.InvalidToken;

        // Reserve a digest before the remote request; reject concurrent local replays.
        // A failed request needs a fresh challenge. Multi-instance replay protection
        // still requires shared state before scaling horizontally.
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        lock (gate)
        {
            var now = DateTimeOffset.UtcNow;
            foreach (var key in used.Where(x => x.Value <= now).Select(x => x.Key).ToArray()) used.Remove(key);
            if (used.Count >= 10000 || used.ContainsKey(digest)) return CaptchaResult.InvalidToken;
            used[digest] = now.AddMinutes(5);
        }
        try
        {
            using var body = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["secret"] = secret, ["response"] = token
            });
            using var response = await clients.CreateClient("AuthCaptcha").PostAsync(Endpoint, body, ct);
            if (!response.IsSuccessStatusCode)
            {
                // 4xx from siteverify means our request/token is rejected;
                // 5xx means the provider itself is failing.
                return ((int)response.StatusCode) >= 500 ? CaptchaResult.Unavailable : CaptchaResult.InvalidToken;
            }
            var result = await response.Content.ReadFromJsonAsync<SiteverifyResult>(cancellationToken: ct);
            if (result is null) return CaptchaResult.Unavailable;
            if (!result.Success) return CaptchaResult.InvalidToken;
            var hostnameMatch = hostnames.Any(host =>
                string.Equals(result.Hostname, host, StringComparison.OrdinalIgnoreCase));
            if (!hostnameMatch) return CaptchaResult.InvalidToken;
            return string.Equals(result.Action, action, StringComparison.Ordinal)
                ? CaptchaResult.Verified
                : CaptchaResult.InvalidToken;
        }
        catch (HttpRequestException) { return CaptchaResult.Unavailable; }
        catch (JsonException) { return CaptchaResult.Unavailable; }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return CaptchaResult.Unavailable; }
    }

    private sealed record SiteverifyResult(
        [property: JsonPropertyName("success")] bool Success,
        [property: JsonPropertyName("hostname")] string? Hostname,
        [property: JsonPropertyName("action")] string? Action);
}
