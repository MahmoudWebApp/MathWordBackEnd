// File: MathWorldAPI/Helpers/RateLimitAuthScope.cs
// Description: v004 — single decision point that scopes the adaptive-auth
// machine-readable code AUTH_RATE_LIMITED to the "auth" rate limiting policy.
//
// The application registers 11 rate limiting policies ("auth",
// "account-password", "password-recovery", "password-reset",
// "email-verification", "contact-form", "answers", "premium-code",
// "notification-stream", "presence", "solution-preview"). They all share one
// global OnRejected handler in Program.cs, which writes the localized
// RateLimitExceeded body, the correlation id and the Retry-After header.
//
// AUTH_RATE_LIMITED is NOT a generic "you are too fast" code: it is the code
// the adaptive-auth clients (web + mobile + scripts) branch on to switch into
// the throttled-login UX. v003 stamped it on EVERY 429, which mislabelled
// unrelated policies — e.g. a student who submits 15 answers in a minute got
// a body that told an auth client the adaptive login throttle had fired. The
// v004 contract: the "auth" policy stamps AUTH_RATE_LIMITED; every other
// policy keeps the pristine-main legacy body (no errorCode field at all) with
// the localized message, correlation id and Retry-After preserved.
//
// The rate limiter middleware itself resolves its policies from the request
// endpoint's EnableRateLimitingAttribute metadata, so reading that same
// metadata here identifies which policy fired without parsing bodies or
// headers. Endpoints WITHOUT rate-limit metadata can only be rejected by a
// global limiter (none is configured in this application): they keep the
// legacy contract, which is the safe default.
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;

namespace MathWorldAPI.Helpers;

public static class RateLimitAuthScope
{
    /// <summary>The login/registration policy that owns the adaptive-auth contract.</summary>
    public const string AuthPolicyName = "auth";

    /// <summary>
    /// True when the rejected request's endpoint is limited by the "auth"
    /// policy, and therefore may carry AUTH_RATE_LIMITED. Null endpoints and
    /// non-auth policies return false (legacy contract preserved).
    /// </summary>
    public static bool IsAuthPolicy(Endpoint? endpoint)
    {
        return endpoint?.Metadata
            .OfType<EnableRateLimitingAttribute>()
            .Any(attribute => string.Equals(
                attribute.PolicyName,
                AuthPolicyName,
                StringComparison.OrdinalIgnoreCase)) == true;
    }
}
