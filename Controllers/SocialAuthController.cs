// File: MathWorldAPI/Controllers/SocialAuthController.cs
// Description: Google authentication and linked Google accounts only.

using System.Security.Claims;
using MathWorldAPI.DTOs;
using MathWorldAPI.Data;
using Microsoft.EntityFrameworkCore;
using MathWorldAPI.Helpers;
using MathWorldAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MathWorldAPI.Controllers
{
    /// <summary>
    /// Handles Google sign-in and Google account linking.
    /// </summary>
    [ApiController]
    [Route("api/auth/social")]
    [EnableRateLimiting("auth")]
    public class SocialAuthController : ControllerBase
    {
        private readonly ISocialAuthService _socialAuthService;
        private readonly ILogger<SocialAuthController> _logger;
        private readonly PlatformActivityAuditWriter _audit;
        private readonly AppDbContext _db;

        /// <summary>
        /// Initializes a new instance of the SocialAuthController.
        /// </summary>
        public SocialAuthController(
            ISocialAuthService socialAuthService,
            ILogger<SocialAuthController> logger,
            PlatformActivityAuditWriter audit,
            AppDbContext db)
        {
            _socialAuthService = socialAuthService;
            _logger = logger;
            _audit = audit;
            _db = db;
        }

        /// <summary>
        /// Authenticates a user using a Google OAuth ID token.
        /// </summary>
        [HttpPost("google")]
        [ProducesResponseType(
            typeof(ApiResponse<AuthResponseDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ApiResponse<AuthResponseDto>),
            StatusCodes.Status401Unauthorized)]
        public async Task<
            ActionResult<ApiResponse<AuthResponseDto>>> GoogleLogin(
            [FromBody] SocialLoginDto dto)
        {
            var language =
                LanguageHelper.GetLanguageFromRequest(Request);
            var responseLanguage =
                DutchContent.EffectiveLanguage(HttpContext, language);
            if (responseLanguage == "nl")
                Response.Headers.ContentLanguage = "nl-NL";

            AuthResponseDto? result;
            try
            {
                result = await _socialAuthService.GoogleLoginAsync(dto,language);
            }
            catch (SocialAccountLinkRequiredException)
            {
                return Conflict(LanguageHelper.ErrorResponse<AuthResponseDto>(
                    "SocialAccountLinkRequired", responseLanguage,
                    StatusCodes.Status409Conflict));
            }
            catch (SocialAccountConflictException)
            {
                return Conflict(LanguageHelper.ErrorResponse<AuthResponseDto>(
                    "SocialAccountAlreadyLinked", responseLanguage,
                    StatusCodes.Status409Conflict));
            }

            if (result == null)
            {
                _logger.LogWarning(
                    "Google authentication failed.");

                return Unauthorized(
                    LanguageHelper.ErrorResponse<AuthResponseDto>(
                        "InvalidGoogleToken",
                        responseLanguage,
                        StatusCodes.Status401Unauthorized));
            }

            _logger.LogInformation(
                "Google authentication succeeded for user {UserId}.",
                result.Id);
            await _audit.TryRecordAsync(result.Id, "LoggedInGoogle");

            return Ok(
                LanguageHelper.SuccessResponse(
                    result,
                    "LoginSuccess",
                    responseLanguage));
        }

        /// <summary>
        /// Current student account-link status. Never expose provider IDs or tokens.
        /// </summary>
        [HttpGet("link-status")]
        [Authorize(Roles = "Student")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> GetLinkStatus(CancellationToken ct)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
                userId <= 0) return Unauthorized();
            if (!await _db.Users.AsNoTracking().AnyAsync(
                u => u.Id == userId && u.Role == "Student" && u.IsActive, ct))
                return Unauthorized();

            var googleLinked = await _db.SocialLogins.AsNoTracking().AnyAsync(
                x => x.UserId == userId && x.Provider == "Google", ct);
            var responseLanguage = DutchContent.EffectiveLanguage(HttpContext, LanguageHelper.GetLanguageFromRequest(Request));
            if (responseLanguage == "nl")
                Response.Headers.ContentLanguage = "nl-NL";
            return Ok(LanguageHelper.SuccessResponse(
                new { GoogleLinked = googleLinked }, "Success",
                responseLanguage));
        }

        /// <summary>
        /// Links Google with an existing signed-in student, only after
        /// validating both the MathWorld JWT and the Google identity token.
        /// </summary>
        [HttpPost("link/google")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<ApiResponse<object>>> LinkGoogle(
            [FromBody] SocialLoginDto dto)
        {
            var responseLanguage = DutchContent.EffectiveLanguage(HttpContext, LanguageHelper.GetLanguageFromRequest(Request));
            if (responseLanguage == "nl")
                Response.Headers.ContentLanguage = "nl-NL";
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var userId))
                return Unauthorized();

            try
            {
                var result = await _socialAuthService.LinkGoogleAsync(userId, dto);
                if (!result)
                    return Unauthorized(LanguageHelper.ErrorResponse<object>(
                        "InvalidGoogleToken", responseLanguage,
                        StatusCodes.Status401Unauthorized));

                return Ok(LanguageHelper.SuccessResponse(
                    new { Linked = true, Provider = "Google" },
                    "SocialAccountLinked", responseLanguage));
            }
            catch (SocialAccountConflictException)
            {
                return Conflict(LanguageHelper.ErrorResponse<object>(
                    "SocialAccountAlreadyLinked", responseLanguage,
                    StatusCodes.Status409Conflict));
            }
        }


    }
}