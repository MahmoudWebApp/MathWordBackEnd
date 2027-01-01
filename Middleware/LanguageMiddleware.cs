// File: MathWorldAPI/Middleware/LanguageMiddleware.cs

using MathWorldAPI.Helpers;
using MathWorldAPI.Services;

namespace MathWorldAPI.Middleware
{
    /// <summary>
    /// Detects the request language and optional Dutch content preview.
    /// Supports both X-Language and Accept-Language headers.
    /// </summary>
    public sealed class LanguageMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<LanguageMiddleware> _logger;

        /// <summary>
        /// Initializes a new instance of the LanguageMiddleware.
        /// </summary>
        public LanguageMiddleware(
            RequestDelegate next,
            ILogger<LanguageMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        /// <summary>
        /// Detects the language and stores it in HttpContext.Items.
        /// </summary>
        public async Task InvokeAsync(HttpContext context)
        {
            var requestedTag = LanguageHelper.GetRequestedLanguageTag(context.Request);
            var language = LanguageHelper.IsEnglishTag(requestedTag) ? "en" : "ar";

            var dutchEnabled = IsDutchContentEnabled(context);
            if (dutchEnabled)
            {
                AppendVaryToken(context.Response.Headers, "X-Language");
                AppendVaryToken(context.Response.Headers, "Accept-Language");

                if (LanguageHelper.IsDutchTag(requestedTag))
                {
                    // Older handlers expect exactly ar/en. Keep English as the fallback.
                    language = "en";
                    context.Items[typeof(DutchContent)] = true;
                    context.Response.Headers.CacheControl = "private, no-store";
                }
            }

            context.Items["Language"] = language;
            context.Response.Headers.ContentLanguage = language;

            _logger.LogDebug(
                "Request language resolved to {Language}.",
                language);

            await _next(context);
        }

        private static bool IsDutchContentEnabled(HttpContext context)
        {
            var flags = context.RequestServices?.GetService<LaunchFeatureFlags>();
            if (flags is not null)
            {
                return flags.DutchContentEnabled;
            }

            return LaunchFeatureFlags.IsDutchContentEnabled(
                context.RequestServices?.GetService<IConfiguration>());
        }

        private static void AppendVaryToken(IHeaderDictionary headers, string token)
        {
            var existing = headers.Vary;
            foreach (var value in existing)
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                var tokens = value.Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                if (tokens.Any(t => string.Equals(t, token, StringComparison.OrdinalIgnoreCase)))
                {
                    return;
                }
            }

            headers.Append("Vary", token);
        }
    }
}