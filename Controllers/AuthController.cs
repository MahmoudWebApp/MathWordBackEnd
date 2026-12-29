// File: MathWorldAPI/Controllers/AuthController.cs

using MathWorldAPI.Data;
using MathWorldAPI.DTOs;
using MathWorldAPI.Helpers;
using MathWorldAPI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace MathWorldAPI.Controllers
{
    /// <summary>
    /// Handles local authentication operations including
    /// user registration and login using JWT tokens.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [EnableRateLimiting("auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly AppDbContext _db;
        private readonly ILogger<AuthController> _logger;
        private readonly PlatformActivityAuditWriter _audit;
        private readonly RegistrationWelcomeService _welcome;
        private readonly AuthCaptchaService _captcha;
        private readonly LoginAttemptPolicy _attemptPolicy;

        /// <summary>
        /// Initializes a new instance of the AuthController.
        /// </summary>
        public AuthController(
            IAuthService authService,
            AppDbContext db,
            ILogger<AuthController> logger,
            PlatformActivityAuditWriter audit,
            RegistrationWelcomeService welcome,
            AuthCaptchaService captcha,
            LoginAttemptPolicy attemptPolicy)
        {
            _authService = authService;
            _db = db;
            _logger = logger;
            _audit = audit;
            _welcome = welcome;
            _captcha = captcha;
            _attemptPolicy = attemptPolicy;
        }

        /// <summary>Stable machine-readable error identifiers. Clients branch on
        /// these codes, never on localized message text. The literals live in
        /// AuthErrorCodes so the rate-limiter OnRejected body uses the same
        /// values (v003 single source of truth).</summary>
        private const string CodeInvalidCredentials = AuthErrorCodes.InvalidCredentials;
        private const string CodeCaptchaRequired = AuthErrorCodes.CaptchaRequired;
        private const string CodeCaptchaInvalid = AuthErrorCodes.CaptchaInvalid;
        private const string CodeCaptchaUnavailable = AuthErrorCodes.CaptchaUnavailable;
        private const string CodeAuthRateLimited = AuthErrorCodes.AuthRateLimited;

        /// <summary>Connection client IP. Trusted on Render via ForwardedHeaders;
        /// direct socket address everywhere else.</summary>
        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

        private static string? NormalizedAccount(LoginDto dto)
        {
            var email = dto.Email?.Trim().ToLowerInvariant();
            return string.IsNullOrWhiteSpace(email) ? null : email;
        }

        private static ActionResult<T> Error<T>(
            ControllerBase self,
            int statusCode,
            string messageKey,
            string errorCode,
            string language,
            int? retryAfter = null)
        {
            var response = LanguageHelper.ErrorResponse<T>(
                messageKey, language, statusCode);
            response.ErrorCode = errorCode;
            if (retryAfter is > 0)
            {
                self.Response.Headers.RetryAfter = retryAfter.Value.ToString();
            }
            return new ActionResult<T>(self.StatusCode(statusCode, response));
        }

        /// <summary>
        /// Registers a new user with the Student role.
        /// </summary>
        /// <returns>
        /// The registered user information and a JWT token.
        /// </returns>
        [HttpPost("register")]
        [ProducesResponseType(
            typeof(ApiResponse<AuthResponseDto>),
            StatusCodes.Status201Created)]
        [ProducesResponseType(
            typeof(ApiResponse<AuthResponseDto>),
            StatusCodes.Status400BadRequest)]
        [ProducesResponseType(
            typeof(ApiResponse<object>),
            StatusCodes.Status429TooManyRequests)]
        public async Task<
            ActionResult<ApiResponse<AuthResponseDto>>> Register(
            [FromBody] RegisterDto dto)
        {
            var language =
                LanguageHelper.GetLanguageFromRequest(Request);
            var responseLanguage =
                DutchContent.EffectiveLanguage(HttpContext, language);
            if (responseLanguage == "nl")
                Response.Headers.ContentLanguage = "nl-NL";

            // Registration stays challenge-protected: it is the primary spam
            // and email-generation surface. The challenge is only demanded
            // when the CAPTCHA feature is enabled server-side; a disabled
            // feature never blocks new students.
            var token = Request.Headers[AuthCaptchaService.Header].FirstOrDefault() ?? dto.CaptchaToken;
            var registration = await _captcha.VerifyDetailedAsync(
                "register", token, HttpContext.RequestAborted);
            switch (registration)
            {
                case CaptchaResult.Verified:
                    break;
                case CaptchaResult.InvalidToken:
                    return Error<ApiResponse<AuthResponseDto>>(this,
                        StatusCodes.Status400BadRequest,
                        string.IsNullOrWhiteSpace(token) ? "CaptchaRequired" : "CaptchaInvalid",
                        string.IsNullOrWhiteSpace(token) ? CodeCaptchaRequired : CodeCaptchaInvalid,
                        responseLanguage);
                case CaptchaResult.Unavailable:
                    return Error<ApiResponse<AuthResponseDto>>(this,
                        StatusCodes.Status503ServiceUnavailable,
                        "CaptchaUnavailable", CodeCaptchaUnavailable, responseLanguage, 60);
            }

            // New accounts can select their stage after registration.
            // If an older client supplies a stage, still validate it strictly.
            if (dto.StageId.HasValue && !await _db.EducationalStages.AsNoTracking()
                .AnyAsync(stage => stage.Id == dto.StageId.Value))
            {
                return BadRequest(
                    LanguageHelper.ErrorResponse<AuthResponseDto>(
                        "StageNotFound", responseLanguage,
                        StatusCodes.Status400BadRequest));
            }

            var result =
                await _authService.RegisterAsync(
                    dto,
                    "Student");

            if (result == null)
            {
                _logger.LogWarning(
                    "Registration was rejected because the submitted identifier already exists.");

                return BadRequest(
                    LanguageHelper.ErrorResponse<AuthResponseDto>(
                        "EmailAlreadyExists",
                        responseLanguage,
                        StatusCodes.Status400BadRequest));
            }

            _logger.LogInformation(
                "User {UserId} registered successfully.",
                result.Id);
            await _audit.TryRecordAsync(result.Id, "Registered");
            await _welcome.QueueForNewStudentAsync(result.Id,language);

            return StatusCode(
                StatusCodes.Status201Created,
                LanguageHelper.SuccessResponse(
                    result,
                    "RegistrationSuccess",
                    responseLanguage,
                    StatusCodes.Status201Created));
        }

        /// <summary>
        /// Authenticates a user using email and password.
        /// CAPTCHA is demanded only when the server-side adaptive policy
        /// requires it; ordinary students are never interrupted.
        /// </summary>
        /// <returns>
        /// The authenticated user information and a JWT token.
        /// </returns>
        [HttpPost("login")]
        [ProducesResponseType(
            typeof(ApiResponse<AuthResponseDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ApiResponse<AuthResponseDto>),
            StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(
            typeof(ApiResponse<object>),
            StatusCodes.Status429TooManyRequests)]
        public async Task<
            ActionResult<ApiResponse<AuthResponseDto>>> Login(
            [FromBody] LoginDto dto)
        {
            var language =
                LanguageHelper.GetLanguageFromRequest(Request);
            var responseLanguage =
                DutchContent.EffectiveLanguage(HttpContext, language);
            if (responseLanguage == "nl")
                Response.Headers.ContentLanguage = "nl-NL";

            var account = NormalizedAccount(dto);
            var clientIp = ClientIp;

            // Server-controlled risk gate. Runs BEFORE credentials and ignores
            // everything the client claims about itself.
            var risk = _attemptPolicy.Evaluate(account, clientIp, DateTimeOffset.UtcNow);
            if (risk.Action == LoginRiskAction.Throttle)
            {
                _logger.LogWarning(
                    "Login throttled by adaptive policy ({Reason}).",
                    risk.Reason);
                return Error<ApiResponse<AuthResponseDto>>(this,
                    StatusCodes.Status429TooManyRequests,
                    "AuthRateLimited", CodeAuthRateLimited, responseLanguage,
                    risk.RetryAfterSeconds);
            }

            var presentedToken =
                Request.Headers[AuthCaptchaService.Header].FirstOrDefault()
                ?? dto.CaptchaToken;
            var captchaMandatory = risk.Action == LoginRiskAction.RequireCaptcha;
            var tokenPresented = !string.IsNullOrWhiteSpace(presentedToken);

            // A presented token is ALWAYS verified (even when not required) so a
            // probing client cannot smuggle garbage through. A required challenge
            // that fails never lets credentials run: fail closed.
            if (captchaMandatory || tokenPresented)
            {
                var captcha = await _captcha.VerifyDetailedAsync(
                    "login", presentedToken, HttpContext.RequestAborted);
                switch (captcha)
                {
                    case CaptchaResult.Verified:
                        break;
                    case CaptchaResult.InvalidToken:
                        // Missing token on a required challenge is a pending
                        // challenge, not a user mistake; keep the message actionable.
                        var missing = !tokenPresented;
                        _logger.LogInformation(
                            "Login challenge outcome: {Outcome} for policy ({Reason}).",
                            missing ? "required" : "invalid", risk.Reason);
                        return Error<ApiResponse<AuthResponseDto>>(this,
                            StatusCodes.Status401Unauthorized,
                            missing ? "CaptchaRequired" : "CaptchaInvalid",
                            missing ? CodeCaptchaRequired : CodeCaptchaInvalid,
                            responseLanguage);
                    case CaptchaResult.Unavailable:
                    case CaptchaResult.Disabled:
                        // v002: Disabled is a distinct outcome from the service
                        // ("verification turned off"), but the policy decision is
                        // identical to Unavailable: a MANDATORY challenge can never
                        // silently pass because the feature flag or configuration is
                        // missing, so both fail closed. When no challenge was
                        // required, an optional presented token is simply not
                        // trusted and the student proceeds.
                        if (captchaMandatory)
                        {
                            var outage = captcha == CaptchaResult.Disabled
                                ? "disabled" : "unavailable";
                            _logger.LogWarning(
                                "Login challenge {State} while policy requires it ({Reason}).",
                                outage, risk.Reason);
                            return Error<ApiResponse<AuthResponseDto>>(this,
                                StatusCodes.Status503ServiceUnavailable,
                                "CaptchaUnavailable", CodeCaptchaUnavailable, responseLanguage, 60);
                        }
                        _logger.LogWarning(
                            "Optional login challenge not verifiable ({State}); continuing without it.",
                            captcha == CaptchaResult.Disabled ? "disabled" : "unavailable");
                        break;
                }
            }

            var (result, errorCode) =
                await _authService.LoginAsync(dto);

            if (result == null)
            {
                _attemptPolicy.RecordFailure(account, clientIp, DateTimeOffset.UtcNow);
                _logger.LogWarning(
                    "Login failed. Error code: {ErrorCode}",
                    errorCode ?? "InvalidCredentials");

                var unauthorized = LanguageHelper.ErrorResponse<AuthResponseDto>(
                    errorCode ?? "InvalidCredentials",
                    responseLanguage,
                    StatusCodes.Status401Unauthorized);
                // A generic code keeps unknown-email and wrong-password
                // responses identical: no account enumeration.
                unauthorized.ErrorCode =
                    errorCode == "InvalidCredentials" ? CodeInvalidCredentials : null;
                return Unauthorized(unauthorized);
            }

            // Success clears ONLY this account's failure ledger. IP-level
            // abuse counters survive a single success by design.
            _attemptPolicy.RecordSuccess(account);
            _logger.LogInformation(
                "User {UserId} logged in successfully.",
                result.Id);
            await _audit.TryRecordAsync(result.Id, "LoggedIn");

            return Ok(
                LanguageHelper.SuccessResponse(
                    result,
                    "LoginSuccess",
                    responseLanguage));
        }
    }
}
