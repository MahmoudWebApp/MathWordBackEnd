// ============================================================================
// File: Program.cs
// Description: Main application entry point for MathWorld API.
// Configures services, middleware, Swagger, authentication, authorization,
// rate limiting, response compression, CORS, database health checks, and logs.
// ============================================================================

using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using MathWorldAPI.Data;
using MathWorldAPI.Filters;
using MathWorldAPI.Helpers;
using MathWorldAPI.Middleware;
using MathWorldAPI.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// FIX: Force WebRootPath to a specific physical path for Docker/Render.
// This guarantees that IWebHostEnvironment.WebRootPath is not null.
builder.Environment.WebRootPath =
    Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

// ============================================================================
// 1. Read and validate required configuration
// ============================================================================

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection must be configured through a secure environment setting.");
}

var jwtKey =
    builder.Configuration["Jwt:Key"];

if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException(
        "Jwt:Key must be configured through a secure environment setting.");
}

var jwtIssuer =
    builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException(
        "Jwt:Issuer is not configured.");

var jwtAudience =
    builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException(
        "Jwt:Audience is not configured.");

if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key must contain at least 32 UTF-8 bytes.");
}

// ============================================================================
// 2. Configure DbContext with PostgreSQL
// ============================================================================

// Force Npgsql client-side pooling even when a legacy hosting connection
// string has Pooling=false. Otherwise every authenticated API request can
// negotiate fresh TCP/TLS connections to the cross-region database.
// Cap one Render instance to 15 open connections on Supabase's free tier.
// This does not change the host, credentials, SSL mode or migration behavior.
var pooledConnection = new Npgsql.NpgsqlConnectionStringBuilder(connectionString)
{
    Pooling = true
};
pooledConnection.MaxPoolSize = Math.Min(pooledConnection.MaxPoolSize, 15);
pooledConnection.MinPoolSize = Math.Min(
    pooledConnection.MinPoolSize, pooledConnection.MaxPoolSize);

// A conservative, configurable connection budget for the temporary shared
// Supabase instance. Do not keep idle server sessions reserved indefinitely.
// Other hosts retain their existing connection settings.
if (pooledConnection.Host?.EndsWith(".pooler.supabase.com", StringComparison.OrdinalIgnoreCase) == true)
{
    var budget = Math.Clamp(builder.Configuration.GetValue("Database:SupabaseMaxPoolSize", 5), 1, 15);
    pooledConnection.MaxPoolSize = Math.Min(pooledConnection.MaxPoolSize, budget);
    pooledConnection.MinPoolSize = 0;
    pooledConnection.ConnectionIdleLifetime = 30;
    pooledConnection.ConnectionPruningInterval = 10;
}

// Aiven's 1 GB PostgreSQL tier shares RAM across PostgreSQL sessions and
// background processes. Limit each API instance to a small client-side pool,
// and release unused sessions quickly. Keep the existing provider, port,
// TLS settings, credentials and any stricter configured maximum intact.
if (pooledConnection.Host?.EndsWith(".aivencloud.com", StringComparison.OrdinalIgnoreCase) == true)
{
    var budget = Math.Clamp(builder.Configuration.GetValue("Database:AivenMaxPoolSize", 5), 1, 15);
    pooledConnection.MaxPoolSize = Math.Min(pooledConnection.MaxPoolSize, budget);
    pooledConnection.MinPoolSize = 0;
    pooledConnection.ConnectionIdleLifetime = 30;
    pooledConnection.ConnectionPruningInterval = 10;
}

// Render is a persistent ASP.NET Core host. Supabase recommends its session
// pooler (port 5432) rather than the transaction pooler (6543) for long-lived
// Npgsql clients. Keep the configured host, user, password, SSL and pool limits.
// Only rewrite the port for Supabase's shared pooler; leave other databases
// and local/test connection strings unchanged. The setting allows rollback
// without changing database credentials if a provider issue is discovered.
if (builder.Configuration.GetValue("Database:PreferSupabaseSessionPooler", true) &&
    pooledConnection.Port == 6543 &&
    pooledConnection.Host?.EndsWith(".pooler.supabase.com",
        StringComparison.OrdinalIgnoreCase) == true)
{
    pooledConnection.Port = 5432;
}

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(pooledConnection.ConnectionString);
});

// ============================================================================
// 3. Register application services
// ============================================================================

// Cache non-personal, aggregated public statistics briefly to reduce DB round trips.
builder.Services.AddMemoryCache();
builder.Services.AddScoped<ProblemCategoryAccessService>();
builder.Services.AddScoped<LearningTrackService>();
builder.Services.AddScoped<PlatformActivityAuditWriter>();
// Lightweight SSE invalidation; per-process only, with polling as fallback.
builder.Services.AddSingleton<NotificationStreamBroker>();
// Invoked only by a future server-side, independently verified payment adapter.
builder.Services.AddScoped<PremiumPaymentSettlementService>();
// Privacy-minimal learner presence: expire stale sessions hourly.
builder.Services.AddHostedService<LearnerPresenceCleanupService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<AuthCaptchaService>();
builder.Services.AddHttpClient("AuthCaptcha", client => { client.Timeout = TimeSpan.FromSeconds(5); })
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
// v004: privacy-safe verification that per-IP attribution works on the real
// deployment (aggregate cardinality counts only; no values are ever logged).
builder.Services.AddSingleton<ClientIpAttributionSampler>();
// Adaptive login risk policy: bounded, expiring, in-memory counters owned by
// the server. Thresholds stay configurable without code changes.
builder.Services.AddSingleton(new LoginAttemptPolicy(new LoginAttemptPolicyOptions
{
    AccountChallengeThreshold = Math.Clamp(builder.Configuration.GetValue("MathWorldAuthPolicy:AccountChallengeThreshold", 3), 2, 20),
    AccountChallengeWindowMinutes = Math.Clamp(builder.Configuration.GetValue("MathWorldAuthPolicy:AccountChallengeWindowMinutes", 10), 1, 60),
    AccountThrottleThreshold = Math.Clamp(builder.Configuration.GetValue("MathWorldAuthPolicy:AccountThrottleThreshold", 5), 3, 50),
    AccountThrottleWindowMinutes = Math.Clamp(builder.Configuration.GetValue("MathWorldAuthPolicy:AccountThrottleWindowMinutes", 15), 2, 120),
    BaseThrottleSeconds = Math.Clamp(builder.Configuration.GetValue("MathWorldAuthPolicy:BaseThrottleSeconds", 30), 10, 300),
    MaxThrottleSeconds = Math.Clamp(builder.Configuration.GetValue("MathWorldAuthPolicy:MaxThrottleSeconds", 900), 60, 3600),
    IpChallengeDistinctAccounts = Math.Clamp(builder.Configuration.GetValue("MathWorldAuthPolicy:IpChallengeDistinctAccounts", 8), 3, 200),
    IpThrottleThreshold = Math.Clamp(builder.Configuration.GetValue("MathWorldAuthPolicy:IpThrottleThreshold", 40), 10, 1000),
    IpThrottleWindowMinutes = Math.Clamp(builder.Configuration.GetValue("MathWorldAuthPolicy:IpThrottleWindowMinutes", 15), 2, 120),
    MaxAccountEntries = Math.Clamp(builder.Configuration.GetValue("MathWorldAuthPolicy:MaxAccountEntries", 20000), 1000, 100000),
    MaxIpEntries = Math.Clamp(builder.Configuration.GetValue("MathWorldAuthPolicy:MaxIpEntries", 20000), 1000, 100000),
}));
builder.Services.AddScoped<AccountPasswordService>();
builder.Services.AddScoped<PasswordRecoveryService>();
builder.Services.AddScoped<EmailVerificationService>();
builder.Services.AddScoped<RegistrationWelcomeService>();
builder.Services.AddScoped<RecoveryEmailQueue>();
builder.Services.AddScoped<BrevoEmailTransport>();
builder.Services.AddHttpClient("BrevoTransactional", client => { client.Timeout = TimeSpan.FromSeconds(15); })
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient("GmailTransactional", client => { client.Timeout = TimeSpan.FromSeconds(15); })
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHostedService<RecoveryEmailWorker>();
builder.Services.AddHostedService<PremiumExpiryNoticeWorker>();
builder.Services.AddScoped<PlatformBrandService>();
builder.Services.AddScoped<ITransactionalEmailSender, SmtpTransactionalEmailSender>();
builder.Services.AddScoped<ISocialAuthService, SocialAuthService>();
builder.Services.AddScoped<IMeiliSearchService, MeiliSearchService>();
builder.Services.AddScoped<AdminBootstrapper>();
builder.Services.AddSingleton<LaunchFeatureFlags>();

// Register ImgBB as a typed HTTP client.
builder.Services.AddHttpClient<IImgBbStorageService, ImgBbStorageService>();

builder.Services.AddHttpClient("GoogleAuth", client =>
{
    client.BaseAddress = new Uri("https://www.googleapis.com/");
    client.Timeout = TimeSpan.FromSeconds(30);
});

// ============================================================================
// 4. Configure JWT authentication
// ============================================================================

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata =
            !builder.Environment.IsDevelopment();

        options.SaveToken = false;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,

                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtKey)),

                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,

                ValidateAudience = true,
                ValidAudience = jwtAudience,

                ValidateLifetime = true,
                RequireExpirationTime = true,

                ClockSkew = TimeSpan.FromSeconds(30)
            };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                // Do not log raw JWT validation exception details or token data.
                context.HttpContext.RequestServices
                    .GetRequiredService<ILogger<Program>>()
                    .LogWarning(
                        "JWT authentication failed ({FailureType}).",
                        context.Exception.GetType().Name);

                return Task.CompletedTask;
            },

            OnTokenValidated = async context =>
            {
                // A correctly signed JWT can outlive account deactivation
                // or an admin role change. Reject stale claims on every request.
                var rawId = context.Principal?
                    .FindFirstValue(ClaimTypes.NameIdentifier);
                var role = context.Principal?
                    .FindFirstValue(ClaimTypes.Role);
                if (!int.TryParse(rawId, out var userId) || userId <= 0 ||
                    !AccountRolePolicy.IsSupportedSessionRole(role))
                {
                    context.Fail("InvalidSessionIdentity");
                    return;
                }

                if (!SessionVersionPolicy.TryReadVersion(
                    context.Principal!.FindAll(SessionVersionPolicy.ClaimName).Select(claim => claim.Value),
                    out var tokenVersion))
                {
                    context.Fail("InvalidSessionVersion");
                    return;
                }

                var database = context.HttpContext.RequestServices
                    .GetRequiredService<AppDbContext>();
                var active = await database.Users.AsNoTracking().AnyAsync(
                    user => user.Id == userId && user.IsActive &&
                        user.Role == role && user.TokenVersion == tokenVersion && !user.StaffSetupPending,
                    context.HttpContext.RequestAborted);
                if (!active)
                    context.Fail("AccountInactiveOrSessionRevoked");
            }
        };
    });

// ============================================================================
// 5. Configure authorization policies
// ============================================================================

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        "AdminOnly",
        policy => policy.RequireRole(AccountRolePolicy.LegacyAdmin));

    options.AddPolicy(
        "StudentOnly",
        policy => policy.RequireRole(AccountRolePolicy.Student));
});

// ============================================================================
// 6. Configure rate limiting
// ============================================================================

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    // Limits login/registration attempts by IP address (the "auth" policy).
    // With ForwardedHeaders enabled below, RemoteIpAddress is the REAL client
    // IP on Render; without it, every student shares the proxy IP and this
    // limiter would collectively throttle the whole platform.
    //
    // v003 school-network balance. The old default (10 requests/minute per
    // IP) throttled real classrooms: a 30-student class logging in through
    // one school NAT crosses 10 requests within seconds, and the whole
    // classroom gets 429s at the bell. Credential-stuffing defense does NOT
    // depend on this limiter: LoginAttemptPolicy enforces per-ACCOUNT
    // challenge/throttle deadlines (3 failures/10min -> CAPTCHA, 5/15min ->
    // progressive throttle), so a high per-IP allowance does not weaken
    // account protection — the abuser's targets stay protected regardless of
    // how many requests the NAT emits. This limiter is purely the volumetric
    // backstop against script floods from one address.
    //  - Default 30/min fits a full classroom's burst at the bell.
    //  - Configurable via RateLimits:AuthPerMinute (clamped 5..120) so a
    //    large school or a stricter operator can tune it per deployment.
    //  - Bounded resources: FixedWindow partitions hold only counters
    //    (QueueLimit=0 — nothing queues or buffers), one small limiter
    //    object per distinct IP; the adaptive policy caps its own ledgers at
    //    MaxAccountEntries/MaxIpEntries. Rejected requests are answered
    //    immediately with 429 + AUTH_RATE_LIMITED + Retry-After.
    options.AddPolicy("auth", httpContext =>
    {
        var partitionKey =
            httpContext.Connection.RemoteIpAddress?.ToString()
            ?? "unknown-client";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Clamp(builder.Configuration.GetValue("RateLimits:AuthPerMinute", 30), 5, 120),
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    // Limit current-password verification independently of login/registration.
    options.AddPolicy("account-password", httpContext =>
    {
        var identity = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var key = identity is null
            ? "ip:" + (httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown")
            : "user:" + identity;
        return RateLimitPartition.GetFixedWindowLimiter(key,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.AddPolicy("password-recovery", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 8, Window = TimeSpan.FromMinutes(1), QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("password-reset", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 8, Window = TimeSpan.FromMinutes(1), QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("email-verification", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _=>new FixedWindowRateLimiterOptions{PermitLimit=8,Window=TimeSpan.FromMinutes(1),QueueLimit=0,AutoReplenishment=true}));

    options.AddPolicy("contact-form", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _=>new FixedWindowRateLimiterOptions{PermitLimit=3,Window=TimeSpan.FromMinutes(15),QueueLimit=0,AutoReplenishment=true}));

    // Limits answer submission by authenticated user ID.
    options.AddPolicy("answers", httpContext =>
    {
        var userId = httpContext.User
            .FindFirstValue(ClaimTypes.NameIdentifier);

        var partitionKey =
            userId
            ?? httpContext.Connection.RemoteIpAddress?.ToString()
            ?? "unknown-client";

        return RateLimitPartition.GetTokenBucketLimiter(
            partitionKey,
            _ => new TokenBucketRateLimiterOptions
            {
                TokenLimit = Math.Clamp(builder.Configuration.GetValue<int>("RateLimits:AnswerTokensPerMinute", 15), 15, 100),
                TokensPerPeriod = Math.Clamp(builder.Configuration.GetValue<int>("RateLimits:AnswerTokensPerMinute", 15), 15, 100),
                ReplenishmentPeriod = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    // Authenticated Premium gift attempts are bounded separately from
    // solving questions and login, limiting abuse without slowing practice.
    options.AddPolicy("premium-code", httpContext =>
    {
        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var partitionKey = userId
            ?? httpContext.Connection.RemoteIpAddress?.ToString()
            ?? "unknown-client";
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 8,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    // Limit opening long-lived SSE streams per authenticated account.
    // Keep normal inbox GET and solving requests in separate budgets.
    options.AddPolicy("notification-stream", httpContext =>
    {
        var id = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? httpContext.Connection.RemoteIpAddress?.ToString()
            ?? "unknown-client";
        return RateLimitPartition.GetFixedWindowLimiter(id,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 12,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    // A student heartbeat is best-effort and cannot flood PostgreSQL.
    // Each learner has a small quota independent of solving questions.
    options.AddPolicy("presence", httpContext =>
    {
        var id = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? httpContext.Connection.RemoteIpAddress?.ToString()
            ?? "unknown-client";
        return RateLimitPartition.GetFixedWindowLimiter(id,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 6,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    // Solution previews have their own bucket; viewing a Premium solution
    // must never consume the answer-submission rate limit.
    options.AddPolicy("solution-preview", httpContext =>
    {
        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var partitionKey = userId
            ?? httpContext.Connection.RemoteIpAddress?.ToString()
            ?? "unknown-client";
        return RateLimitPartition.GetTokenBucketLimiter(
            partitionKey,
            _ => new TokenBucketRateLimiterOptions
            {
                TokenLimit = 30,
                TokensPerPeriod = 30,
                ReplenishmentPeriod = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.OnRejected = async (
        context,
        cancellationToken) =>
    {
        var language =
            context.HttpContext.Items["Language"]?.ToString()
            ?? "ar";

        var response =
            LanguageHelper.ErrorResponse<object>(
                "RateLimitExceeded",
                language,
                StatusCodes.Status429TooManyRequests);

        // v004: AUTH_RATE_LIMITED is the ADAPTIVE-AUTH contract code and is
        // stamped ONLY for the "auth" policy (login/registration), which is
        // the policy the adaptive clients branch on. v003 stamped it on every
        // 429 across all 11 policies, mislabelling unrelated throttles (e.g.
        // answer-submission) as an auth throttle. Every other policy keeps
        // the pristine-main legacy body: localized RateLimitExceeded message,
        // correlation id and NO errorCode field (omitted when null), so older
        // clients see byte-identical behaviour. The localized message,
        // correlation id and Retry-After below are preserved for ALL
        // policies.
        if (RateLimitAuthScope.IsAuthPolicy(
                context.HttpContext.GetEndpoint()))
        {
            response.ErrorCode = AuthErrorCodes.AuthRateLimited;
        }
        response.CorrelationId =
            context.HttpContext.TraceIdentifier;

        // Fixed-window limiters expose when the window resets, so clients and
        // the adaptive-auth UI can show a real wait instead of guessing.
        if (context.Lease.TryGetMetadata(
                System.Threading.RateLimiting.MetadataName.RetryAfter,
                out var retryAfter) && retryAfter is TimeSpan span && span > TimeSpan.Zero)
        {
            context.HttpContext.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(span.TotalSeconds)).ToString();
        }

        context.HttpContext.Response.ContentType =
            "application/json";

        await context.HttpContext.Response.WriteAsync(
            JsonSerializer.Serialize(response),
            cancellationToken);
    };
});

// ============================================================================
// 7. Configure form options for file uploads
// ============================================================================

builder.Services.Configure<FormOptions>(options =>
{
    // Maximum size for multipart form data: 10 MB.
    options.MultipartBodyLengthLimit =
        10 * 1024 * 1024;

    // Maximum size for individual form values: 2 MB.
    options.ValueLengthLimit =
        2 * 1024 * 1024;

    // Maximum number of form values.
    options.ValueCountLimit = 1000;
});

// ============================================================================
// 8. Configure controllers and JSON serialization
// ============================================================================

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        // Ignore reference cycles to prevent serialization errors.
        options.JsonSerializerOptions.ReferenceHandler =
            System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;

        // Keep PascalCase property names.
        options.JsonSerializerOptions.PropertyNamingPolicy = null;

        // Do not serialize null properties.
        options.JsonSerializerOptions.DefaultIgnoreCondition =
            System.Text.Json.Serialization.JsonIgnoreCondition
                .WhenWritingNull;
    });

// ============================================================================
// 9. Configure response compression
// ============================================================================

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

// ============================================================================
// 10. Configure Swagger/OpenAPI
// ============================================================================

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc(
        "v1",
        new OpenApiInfo
        {
            Title = "MathWorld API",
            Version = "v1",
            Description =
                "API for MathWorld - Math Problems Platform"
        });

    // JWT Bearer authentication.
    options.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Description =
                "Enter your JWT token without the word Bearer.",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.Http,
            Scheme = "Bearer",
            BearerFormat = "JWT"
        });

    options.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });

    // Auto-documents [FromForm] endpoints.
    options.OperationFilter<DynamicFormDataOperationFilter>();
});

// ============================================================================
// 11. Configure CORS for frontend applications
// ============================================================================

var configuredOrigins =
    builder.Configuration
        .GetSection("Cors:Origins")
        .Get<string[]>();

// Exact, first-party production hosts must remain available even when
// Cors:Origins is configured separately on Render. Never allow *.vercel.app.
var allowedOrigins =
    (configuredOrigins is { Length: > 0 }
        ? configuredOrigins
        : new[]
        {
            "http://localhost:3000",
            "http://localhost:3001",
            "http://localhost:5173",
            "https://localhost:3000",
            "https://localhost:3001",
            "https://localhost:5173",
            "https://mathwords.netlify.app"
        })
    .Concat(new[]
    {
        "https://mathwords.netlify.app",
        "https://math-world-frontend.vercel.app",
        "https://math-world-frontend-mahmouds-projects-0868fac1.vercel.app",
        "https://math-world-frontend-git-main-mahmouds-projects-0868fac1.vercel.app"
    })
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            // Retry-After accompanies adaptive-auth throttling so the web
            // client can surface a real wait; CORS would otherwise hide it.
            .WithExposedHeaders("X-Total-Count", "X-Due-Count", "Retry-After")
            .AllowCredentials();
    });
});

// ============================================================================
// Build the application
// ============================================================================

var app = builder.Build();

// ============================================================================
// 12. Apply migrations when explicitly enabled
// ============================================================================

if (app.Configuration.GetValue<bool>(
        "Database:ApplyMigrationsOnStartup"))
{
    using var migrationScope =
        app.Services.CreateScope();

    var database = migrationScope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    try
    {
        await database.Database.MigrateAsync();

        Console.WriteLine(
            "Database migrated successfully!");
    }
    catch (Exception exception)
    {
        Console.WriteLine(
            $"Database migration error: {exception.Message}");

        throw;
    }
}
else
{
    Console.WriteLine(
        "Automatic database migrations are disabled.");
}

// ============================================================================
// 13. Create the initial administrator when explicitly enabled
// ============================================================================

using (var bootstrapScope = app.Services.CreateScope())
{
    var bootstrapper = bootstrapScope.ServiceProvider
        .GetRequiredService<AdminBootstrapper>();

    await bootstrapper.EnsureAdminAsync();
}

// ============================================================================
// 14. Configure middleware pipeline
// ============================================================================

// Render terminates TLS at its edge proxy. Without this, RemoteIpAddress is
// the Render proxy for EVERY client: per-IP rate limits collapse into one
// shared bucket and the adaptive login policy cannot see real client IPs.
//
// v003 trust model (verified empirically against the real .NET 10 middleware
// with a boot harness replaying the exact header chains Render produces):
//
// 1. ForwardLimit is pinned to 1. The middleware processes chain entries
//    right-to-left, so only the entry APPENDED by the nearest hop (Render's
//    edge, which appends the connecting client per the X-Forwarded-For
//    convention) can set RemoteIpAddress. Entries the client injected to the
//    left of that are consumed and discarded, never trusted. Measured: a
//    spoofed "X-Forwarded-For: 203.0.113.50, 198.51.100.7" resolves to
//    198.51.100.7 — the spoofed entry is never applied.
// 2. RequireHeaderSymmetry is FALSE on Render (explicitly assigned now; the
//    shipped constructor default is also false, so v002's log line claiming
//    "true" described a value that never existed). Why false is the correct
//    Render value, measured: with symmetry ON, a client that injects its own
//    X-Forwarded-For entry makes the For/Proto counts asymmetric and the
//    middleware REFUSES to apply any forwarded header, so RemoteIpAddress
//    falls back to the socket address — on Render, the shared edge IP. That
//    collapses every such client into ONE rate-limit bucket (the exact
//    shared-bucket failure mode this design avoids) and lets any miscreant
//    degrade per-IP attribution from a single request. Symmetry OFF + the
//    ForwardLimit=1 boundary above keeps attribution correct and prevents
//    spoofing without refusing valid traffic. Set
//    TrustedProxy:RequireHeaderSymmetry=true ONLY for self-managed proxies
//    that always write BOTH headers and strip client-supplied ones (nginx
//    with proxy_set_header) — asymmetry there then falls back safely to the
//    proxy socket.
// 3. KnownProxies / KnownIPNetworks stay EMPTY by default because Render's
//    edge IPs are not statically enumerable; strict attestation would refuse
//    every forwarded header and collapse per-IP rate limiting again. When the
//    deployment's proxy range IS known (self-hosted nginx, internal LB), set
//    TrustedProxy:KnownIPNetworks (CIDR) or TrustedProxy:KnownProxies (IPs)
//    and unknown peers are refused outright instead.
// 4. TrustForwardedHeaders=false disables the middleware entirely for
//    deployments that terminate proxying themselves.
// The effective policy is logged once at startup FROM THE BOUND OPTION
// VALUES (no secrets, no hardcoded claims).
if (app.Configuration.GetValue("TrustedProxy:TrustForwardedHeaders", true))
{
    var forwardedOptions = new ForwardedHeadersOptions
    {
        ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
        ForwardLimit = Math.Clamp(
            app.Configuration.GetValue("TrustedProxy:ForwardLimit", 1), 1, 5),
        // v003: explicitly assigned so the implementation, the log and any
        // future framework default change can never drift apart again.
        RequireHeaderSymmetry = app.Configuration.GetValue(
            "TrustedProxy:RequireHeaderSymmetry", false)
    };
    // The shipped constructor pre-seeds both sets with loopback. Left in
    // place, that silently enables strict attestation: on Render the edge is
    // NOT loopback, so every forwarded header would be refused and per-IP
    // rate limiting would collapse back to one shared bucket (caught by the
    // v002 boot test, which logged the attested policy instead of the
    // immediate-hop policy). Empty by default = trust the immediate hop; the
    // config entries below re-enable attestation when the proxy IS enumerable.
    forwardedOptions.KnownProxies.Clear();
    forwardedOptions.KnownIPNetworks.Clear();
    foreach (var proxy in ParseIpList(
        app.Configuration["TrustedProxy:KnownProxies"]))
    {
        forwardedOptions.KnownProxies.Add(proxy);
    }
    foreach (var network in ParseCidrList(
        app.Configuration["TrustedProxy:KnownIPNetworks"]))
    {
        forwardedOptions.KnownIPNetworks.Add(network);
    }
    app.UseForwardedHeaders(forwardedOptions);
    // v003: the log is DERIVED from the bound option values, so the message
    // can no longer claim a policy the runtime is not actually using.
    var attestation = forwardedOptions.KnownProxies.Count == 0 &&
        forwardedOptions.KnownIPNetworks.Count == 0
        ? "accepted from the immediate hop only (no known-proxy attestation; " +
          "set TrustedProxy:KnownIPNetworks to enable strict attestation)"
        : $"attested against {forwardedOptions.KnownProxies.Count} explicit " +
          $"proxies and {forwardedOptions.KnownIPNetworks.Count} known networks";
    Console.WriteLine(
        $"Trusted proxy policy: forwarded headers {attestation}, " +
        $"ForwardLimit={forwardedOptions.ForwardLimit} " +
        $"(only the nearest hop's appended entry is applied), " +
        $"RequireHeaderSymmetry={forwardedOptions.RequireHeaderSymmetry}" +
        (forwardedOptions.RequireHeaderSymmetry
            ? " (asymmetric forwarded header sets fall back to the connection address)"
            : " (asymmetric sets still apply the bounded entries; Render edge)") +
        ".");
}
else
{
    Console.WriteLine(
        "Trusted proxy policy: forwarded headers IGNORED " +
        "(TrustedProxy:TrustForwardedHeaders=false).");
}

// v004: CAPTCHA configuration-readiness diagnostic. States what verification
// will enforce using the same code path as the service itself (counts and
// SET/MISSING verdicts only — the secret key, the site key and hostname
// values are NEVER printed), so an operator sees the silent failure modes
// (missing SiteKey -> hosted challenge page unavailable for Flutter; missing
// frontend-origin Hostnames entry -> web widget tokens rejected) at startup
// instead of as student-visible CAPTCHA errors. Read-only: mandatory
// challenges keep failing closed exactly as before.
Console.WriteLine(CaptchaReadiness.Describe(CaptchaReadiness.Inspect(
    app.Services.GetRequiredService<AuthCaptchaService>(),
    app.Configuration)));

// Parses "1.2.3.4, 5.6.7.8" into concrete proxy addresses; invalid entries
// fail startup so a typo can never silently weaken proxy attestation.
static System.Collections.Generic.List<System.Net.IPAddress> ParseIpList(
    string? raw)
{
    var result = new System.Collections.Generic.List<System.Net.IPAddress>();
    if (string.IsNullOrWhiteSpace(raw)) return result;
    foreach (var token in raw.Split(',', StringSplitOptions.RemoveEmptyEntries |
        StringSplitOptions.TrimEntries))
    {
        if (!System.Net.IPAddress.TryParse(token, out var address))
        {
            throw new InvalidOperationException(
                $"TrustedProxy:KnownProxies contains an invalid IP address: '{token}'.");
        }
        result.Add(address);
    }
    return result;
}

// Parses "10.0.0.0/8, 192.168.0.0/16" into proxy networks; invalid CIDR
// entries fail startup for the same reason as invalid proxy IPs.
static System.Collections.Generic.List<System.Net.IPNetwork> ParseCidrList(
    string? raw)
{
    var result = new System.Collections.Generic.List<System.Net.IPNetwork>();
    if (string.IsNullOrWhiteSpace(raw)) return result;
    foreach (var token in raw.Split(',', StringSplitOptions.RemoveEmptyEntries |
        StringSplitOptions.TrimEntries))
    {
        if (!System.Net.IPNetwork.TryParse(token, out var network))
        {
            throw new InvalidOperationException(
                $"TrustedProxy:KnownIPNetworks contains an invalid CIDR network: '{token}'.");
        }
        result.Add(network);
    }
    return result;
}

// Add a unique identifier to each request.
app.UseMiddleware<CorrelationIdMiddleware>();

// v004: privacy-safe per-IP attribution sampling on the login paths. Runs
// after UseForwardedHeaders above, so it counts what the limiters will
// actually key on. Aggregate cardinality only — see
// Services/ClientIpAttributionSampler.cs; no endpoint, no values, no storage.
var clientIpAttributionSampler =
    app.Services.GetRequiredService<ClientIpAttributionSampler>();
app.Use(async (context, next) =>
{
    clientIpAttributionSampler.Record(context);
    await next(context);
});

// Catch unhandled exceptions from the remaining pipeline.
app.UseMiddleware<GlobalExceptionMiddleware>();

// Prevent intermediaries from storing credentials, personalized API data,
// or authentication failures, even when a controller omits ResponseCache.
// Register before the downstream middleware so OnStarting applies last.
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    if (path.StartsWithSegments("/api") &&
        (path.StartsWithSegments("/api/auth") ||
         context.Request.Headers.ContainsKey("Authorization")))
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["Cache-Control"] = "no-store, private";
            context.Response.Headers["Pragma"] = "no-cache";
            context.Response.Headers.Remove("Expires");
            return Task.CompletedTask;
        });
    }
    await next(context);
});


app.UseResponseCompression();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "MathWorld API v1");

        options.RoutePrefix = "swagger";
    });
}

// Render terminates HTTPS at the proxy level.
// Enable this locally only when HTTPS is configured correctly.
// app.UseHttpsRedirection();

app.UseRouting();

// Record low-cardinality request metrics and structured duration logs.
// Keep this after routing so /api/problems/{id} is recorded as a template.
app.UseMiddleware<RequestTelemetryMiddleware>();

// CORS must run before authentication and authorization.
app.UseCors("Frontend");

// Serve files from wwwroot.
app.UseStaticFiles();

// Detect request language before controllers run.
app.UseMiddleware<LanguageMiddleware>();

app.UseAuthentication();

// Supervisors are denied by default, including legacy generic [Authorize]
// endpoints. New staff endpoints must explicitly opt in, then check permission
// and ownership themselves. Existing Admin/Student contracts stay unchanged.
app.UseMiddleware<SupervisorBoundaryMiddleware>();
app.UseMiddleware<StudentOnboardingBoundaryMiddleware>();

// Rate limiting runs after authentication so it can use the user ID.
app.UseRateLimiter();

app.UseAuthorization();

// Store successful user/admin command metadata after authorization.
// No request bodies, email addresses, tokens or raw query strings.
app.UseMiddleware<PlatformActivityAuditMiddleware>();

app.MapControllers();

// ============================================================================
// 15. Health check endpoint
// ============================================================================

app.MapGet(
        "/health",
        async (
            AppDbContext database,
            CancellationToken cancellationToken) =>
        {
            var databaseAvailable =
                await database.Database.CanConnectAsync(
                    cancellationToken);

            if (!databaseAvailable)
            {
                return Results.Json(
                    new
                    {
                        status = "unhealthy",
                        database = "unavailable",
                        timestamp = DateTime.UtcNow,
                        service = "MathWorld-Backend",
                        version = "1.0.0"
                    },
                    statusCode:
                        StatusCodes.Status503ServiceUnavailable);
            }

            return Results.Ok(
                new
                {
                    status = "healthy",
                    database = "available",
                    timestamp = DateTime.UtcNow,
                    service = "MathWorld-Backend",
                    version = "1.0.0"
                });
        })
    .AllowAnonymous();

// Liveness checks the process only (no database dependency).
app.MapGet(
        "/health/live",
        () => Results.Ok(new
        {
            status = "alive",
            service = "MathWorld-Backend"
        }))
    .AllowAnonymous();

// Readiness checks connectivity AND whether EF Core schema migrations are
// up to date. A reachable database with an outdated schema caused HTTP 500
// logins during the 2026-11-13 learning-stage rollout.
// Do not apply migrations in the readiness endpoint or expose schema details.
app.MapGet(
        "/health/ready",
        async (
            AppDbContext database,
            ILogger<Program> logger,
            CancellationToken cancellationToken) =>
        {
            using var timeout =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(3));

            try
            {
                if (await database.Database.CanConnectAsync(timeout.Token))
                {
                    // Read-only check: EF migrations must already have been
                    // applied by an explicit migration release step.
                    // CanConnectAsync alone returns true for a missing column.
                    var pending = await database.Database.GetPendingMigrationsAsync(
                        timeout.Token);

                    if (pending.Any())
                    {
                        logger.LogWarning(
                            "Database readiness blocked: {Count} unapplied EF migrations.",
                            pending.Count());

                        return Results.Json(
                            new
                            {
                                status = "unready",
                                database = "available",
                                schema = "outdated"
                            },
                            statusCode: StatusCodes.Status503ServiceUnavailable);
                    }

                    return Results.Ok(new
                    {
                        status = "ready",
                        database = "available",
                        schema = "current"
                    });
                }
            }
            catch (Exception exception)
                when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(
                    exception,
                    "Database readiness probe failed.");
            }

            return Results.Json(
                new
                {
                    status = "unready",
                    database = "unavailable"
                },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        })
    .AllowAnonymous();

// ============================================================================
// 15b. Hosted CAPTCHA challenge page for the native student app
// ============================================================================

// The Flutter WebView loads this page directly from the API origin, so the
// challenge never depends on frontend hosting (Vercel Deployment Protection
// redirected the old frontend-hosted page to a Vercel SSO login, which the
// app correctly refused to follow). The page contains no secrets: the site
// key is public, no cookies are read or set, and no redirect targets exist.
//
// v002: the widget logic lives in Services/CaptchaChallengePage.cs as a
// static, human-readable template; the smoke test renders it and verifies
// the JavaScript with `node --check` (v001 interpolated values into a
// hand-minified script and left the try block unclosed, which shipped
// "SyntaxError: Unexpected token ')'" to every WebView load).
app.MapGet("/captcha-challenge",
        (HttpContext context, IConfiguration configuration) =>
        {
            var action = context.Request.Query["action"].ToString();
            var lang = context.Request.Query["lang"].ToString();
            var ar = lang != "en";
            var siteKey = configuration["MathWorldCaptcha:SiteKey"]?.Trim() ?? string.Empty;
            var captchaEnabled = configuration.GetValue<bool>("MathWorldCaptcha:Enabled");
            var validAction = action is "login" or "register" or "forgot-password" or "reset-password";
            var validKey = System.Text.RegularExpressions.Regex.IsMatch(
                siteKey, @"^[A-Za-z0-9_-]{1,128}$");
            var label = ar ? "التحقق الأمني" : "Security verification";
            var unavailable = ar ? "التحقق غير متاح حالياً." : "Verification is currently unavailable.";
            var expired = ar ? "انتهت صلاحية التحقق، جارٍ التحديث." : "Verification expired; reloading.";
            // The page is served only when verification is actually enabled and
            // both the action and the public site key are valid; otherwise the
            // student sees the unavailable notice instead of a widget whose
            // token could never be verified.
            var inlineScript = captchaEnabled && validAction && validKey
                ? CaptchaChallengePage.Script.Replace("__CONFIG__", JsonSerializer.Serialize(new
                    {
                        siteKey,
                        action,
                        language = ar ? "ar" : "en",
                        unavailable,
                        expired
                    }))
                : string.Empty;
            var script = inlineScript.Length == 0
                ? string.Empty
                : CaptchaChallengePage.LoaderTag + "\n" +
                  "<script nonce=\"{NONCE}\">\n" + inlineScript + "</script>";
            var nonce = Guid.NewGuid().ToString("N");
            var html = $@"<!doctype html><html lang=""{(ar ? "ar" : "en")}"" dir=""{(ar ? "rtl" : "ltr")}""><head><meta charset=""utf-8""><meta name=""viewport"" content=""width=device-width, initial-scale=1""><title>{label}</title></head><body><main><h1>{label}</h1><div id=""challenge""></div><p id=""status"" role=""status"">{(script.Length == 0 ? unavailable : string.Empty)}</p></main>{script.Replace("{NONCE}", nonce)}</body></html>";
            context.Response.Headers["Cache-Control"] = "no-store";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            context.Response.Headers["Content-Security-Policy"] =
                $"default-src 'none'; script-src 'nonce-{nonce}' https://challenges.cloudflare.com; " +
                "frame-src https://challenges.cloudflare.com; connect-src https://challenges.cloudflare.com; " +
                "style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'; frame-ancestors 'self'";
            return Results.Content(html, "text/html; charset=utf-8");
        })
    .AllowAnonymous();

// ============================================================================
// Start the application
// ============================================================================

Console.WriteLine("MathWorld API is running!");
Console.WriteLine(
    $"Environment: {app.Environment.EnvironmentName}");
Console.WriteLine(
    $"Swagger UI: https://localhost:{builder.Configuration["HttpsPort"] ?? "7000"}/swagger");
Console.WriteLine(
    $"Base URL: https://localhost:{builder.Configuration["HttpsPort"] ?? "7000"}/api");

app.Run();