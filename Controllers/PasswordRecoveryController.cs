using System.ComponentModel.DataAnnotations;
using MathWorldAPI.Helpers;
using MathWorldAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MathWorldAPI.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
[EnableRateLimiting("password-recovery")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PasswordRecoveryController(PasswordRecoveryService recovery, AuthCaptchaService captcha) : ControllerBase
{
    public sealed record ForgotRequest([Required, StringLength(254)] string Email);
    public sealed record ResetRequest([Required, StringLength(64)] string Token,
        [Required, StringLength(128)] string NewPassword, [Required, StringLength(128)] string ConfirmPassword);

    private const string CodeCaptchaRequired = "CAPTCHA_REQUIRED";
    private const string CodeCaptchaInvalid = "CAPTCHA_INVALID";
    private const string CodeCaptchaUnavailable = "CAPTCHA_UNAVAILABLE";

    /// <summary>Verifies the presented challenge and maps the outcome to a
    /// consistent error response. Email generation stays protected: the
    /// challenge is demanded whenever the CAPTCHA feature is enabled.</summary>
    private async Task<IActionResult?> ChallengeOrErrorAsync(string action, string? token, string language)
    {
        var result = await captcha.VerifyDetailedAsync(action, token, HttpContext.RequestAborted);
        return result switch
        {
            CaptchaResult.Verified => null,
            // v002: verification disabled = no challenge is demanded here (the
            // recovery flow only demands one while CAPTCHA is enabled), so the
            // request proceeds without a token. Enabled-but-misconfigured stays
            // a fail-closed outage.
            CaptchaResult.Disabled => null,
            CaptchaResult.InvalidToken => ChallengeError(
                string.IsNullOrWhiteSpace(token) ? "CaptchaRequired" : "CaptchaInvalid",
                string.IsNullOrWhiteSpace(token) ? CodeCaptchaRequired : CodeCaptchaInvalid,
                language, 400),
            CaptchaResult.Unavailable => ChallengeError("CaptchaUnavailable", CodeCaptchaUnavailable, language, 503, 60),
            _ => ChallengeError("CaptchaInvalid", CodeCaptchaInvalid, language, 400),
        };
    }

    private IActionResult ChallengeError(string messageKey, string errorCode, string language, int status, int? retryAfter = null)
    {
        var response = LanguageHelper.ErrorResponse<object>(messageKey, language, status,
            new Dictionary<string, List<string>> { ["Captcha"] = [messageKey] });
        response.ErrorCode = errorCode;
        if (retryAfter is > 0)
        {
            Response.Headers.RetryAfter = retryAfter.Value.ToString();
        }
        return StatusCode(status, response);
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> Forgot(ForgotRequest request, CancellationToken ct)
    {
        var language = LanguageHelper.GetLanguageFromRequest(Request);
        var responseLanguage = DutchContent.EffectiveLanguage(HttpContext, language);
        if (responseLanguage == "nl")
            Response.Headers.ContentLanguage = "nl-NL";
        var challenge = await ChallengeOrErrorAsync(
            "forgot-password", Request.Headers[AuthCaptchaService.Header].FirstOrDefault(), responseLanguage);
        if (challenge != null) return challenge;

        var start = System.Diagnostics.Stopwatch.StartNew();
        var outcome = await recovery.RequestAsync(request.Email, language, ct);
        // Avoid an obvious synchronous delivery or lookup timing signal.
        var remaining = TimeSpan.FromMilliseconds(250) - start.Elapsed;
        if (remaining > TimeSpan.Zero) await Task.Delay(remaining, ct);
        if (outcome == RecoveryRequestResult.InvalidEmail)
            return BadRequest(LanguageHelper.ErrorResponse<object>("RecoveryInvalidEmail", responseLanguage, 400, new Dictionary<string, List<string>> { ["Email"] = ["RecoveryInvalidEmail"] }));
        if (outcome == RecoveryRequestResult.Unavailable)
            return StatusCode(503, LanguageHelper.ErrorResponse<object>("RecoveryTemporarilyUnavailable", responseLanguage, 503));

        // Unknown addresses answer with the same accepted envelope as known
        // ones: an unregistered email is never confirmed to the caller, which
        // removes the account-existence oracle. Delivery rules stay unchanged.
        return Accepted(LanguageHelper.SuccessResponse(new { Accepted = true }, "PasswordRecoveryRequested", responseLanguage, 202));
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting("password-reset")]
    public async Task<IActionResult> Reset(ResetRequest request, CancellationToken ct)
    {
        var language = LanguageHelper.GetLanguageFromRequest(Request);
        var responseLanguage = DutchContent.EffectiveLanguage(HttpContext, language);
        if (responseLanguage == "nl")
            Response.Headers.ContentLanguage = "nl-NL";
        var challenge = await ChallengeOrErrorAsync(
            "reset-password", Request.Headers[AuthCaptchaService.Header].FirstOrDefault(), responseLanguage);
        if (challenge != null) return challenge;
        if (!AccountPasswordService.IsValidNewPassword(request.NewPassword) ||
            !string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
            return BadRequest(LanguageHelper.ErrorResponse<object>("InvalidNewPassword", responseLanguage));
        if (!await recovery.ResetAsync(request.Token, request.NewPassword, language, ct))
            return BadRequest(LanguageHelper.ErrorResponse<object>("InvalidResetToken", responseLanguage));
        return Ok(LanguageHelper.SuccessResponse(new { RequiresSignIn = true }, "PasswordResetSuccess", responseLanguage));
    }
}
