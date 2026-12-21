// File: MathWorldAPI/Helpers/AuthErrorCodes.cs
// Description: Single source of truth for the adaptive-auth machine-readable
// error identifiers. Clients branch on these codes, never on localized
// message text. AuthController aliases them; the rate-limiter OnRejected
// handler in Program.cs uses them for its JSON body, so a 429 rejection and
// an adaptive-policy throttle carry the SAME contract code.
namespace MathWorldAPI.Helpers;

internal static class AuthErrorCodes
{
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string CaptchaRequired = "CAPTCHA_REQUIRED";
    public const string CaptchaInvalid = "CAPTCHA_INVALID";
    public const string CaptchaUnavailable = "CAPTCHA_UNAVAILABLE";
    public const string AuthRateLimited = "AUTH_RATE_LIMITED";
}
