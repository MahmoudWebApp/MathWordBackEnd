using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using MathWorldAPI.Data;
using MathWorldAPI.Helpers;
using MathWorldAPI.Models;
using MathWorldAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace MathWorldAPI.Controllers;

/// <summary>
/// Single-use 100% Premium access gifts. No payment or percentage-off checkout
/// is implemented. The redeemable value is returned once on creation and
/// stored as a SHA-256 hash. Gift codes are 144 bits of cryptographic entropy.
/// </summary>
[ApiController]
[Route("api")]
[Authorize]
public sealed class PremiumAccessCodesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly NotificationStreamBroker _stream;
    private readonly RecoveryEmailQueue _emailQueue;
    public PremiumAccessCodesController(AppDbContext db, NotificationStreamBroker stream, RecoveryEmailQueue emailQueue)
    {
        _db = db;
        _stream = stream;
        _emailQueue = emailQueue;
    }

    public sealed class CreateCodeRequest
    {
        public string Label { get; set; } = "";
        public bool IsTestCode { get; set; }
        public int PremiumDays { get; set; } = 365;
        public int ExpiresInDays { get; set; } = 30;
    }

    public sealed class RedeemCodeRequest
    {
        public string Code { get; set; } = "";
    }

    private async Task<int?> ActiveUserId(string role, CancellationToken ct)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) || id <= 0)
            return null;
        return await _db.Users.AsNoTracking().AnyAsync(
            u => u.Id == id && u.Role == role && u.IsActive, ct) ? id : null;
    }

    [HttpPost("admin/premium-codes")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateCodeRequest? request,
        CancellationToken ct)
    {
        var admin = await ActiveUserId("Admin", ct);
        if (admin is null) return Forbid();
        var label = request?.Label?.Trim() ?? "";
        if (label.Length is < 3 or > 80 ||
            request!.PremiumDays is < 1 or > 365 ||
            request.ExpiresInDays is < 1 or > 365)
            return BadRequest(new { Message = "InvalidPremiumCodeSettings" });

        var now = DateTime.UtcNow;
        var random = Convert.ToHexString(RandomNumberGenerator.GetBytes(18));
        var normalized = "MW" + random;
        var display = $"MW-{random[..12]}-{random[12..24]}-{random[24..]}";
        var code = new PremiumAccessCode
        {
            CodeHash = Digest(normalized),
            Label = label,
            PremiumDays = request.PremiumDays,
            IsTestCode = request.IsTestCode,
            CreatedByAdminId = admin.Value,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(request.ExpiresInDays)
        };
        _db.PremiumAccessCodes.Add(code);
        await _db.SaveChangesAsync(ct);

        // One-time plaintext only in this response; never re-exposed in lists.
        Response.Headers.CacheControl = "no-store";
        return Ok(new
        {
            code.Id, Code = display, code.Label, code.PremiumDays, code.IsTestCode,
            code.CreatedAtUtc, code.ExpiresAtUtc, SingleUse = true,
            DiscountType = "Gift100Percent", PaymentRequired = false
        });
    }

    [HttpGet("admin/premium-codes")]
    [Authorize(Roles = "Admin")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> List([FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, [FromQuery] string? status = null, CancellationToken ct = default)
    {
        if (await ActiveUserId("Admin", ct) is null) return Forbid();
        if (page < 1 || pageSize is < 1 or > 50 ||
            (long)(page - 1) * pageSize > int.MaxValue)
            return BadRequest(new { Message = "InvalidPagination" });

        var now = DateTime.UtcNow;
        var query = _db.PremiumAccessCodes.AsNoTracking();
        switch (status)
        {
            case null: case "All": break;
            case "Available": query = query.Where(x => x.RedeemedAtUtc == null && x.RevokedAtUtc == null && x.ExpiresAtUtc > now); break;
            case "Redeemed": query = query.Where(x => x.RedeemedAtUtc != null && x.RedeemedByUserId != null); break;
            case "Expired": query = query.Where(x => x.RedeemedAtUtc == null && x.RevokedAtUtc == null && x.ExpiresAtUtc <= now); break;
            case "Revoked": query = query.Where(x => x.RevokedAtUtc != null); break;
            case "Test": query = query.Where(x => x.IsTestCode); break;
            case "Orphaned": query = query.Where(x => x.RedeemedAtUtc != null && x.RedeemedByUserId == null); break;
            default: return BadRequest(new { Message = "InvalidPremiumCodeFilter" });
        }
        var deletable = DeletableCodes(now);
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new
            {
                x.Id, x.Label, x.PremiumDays, x.IsTestCode, x.CreatedByAdminId,
                x.CreatedAtUtc, x.ExpiresAtUtc, x.RedeemedByUserId,
                x.RedeemedAtUtc, x.RevokedAtUtc,
                CanDelete = deletable.Any(d => d.Id == x.Id)
            }).ToListAsync(ct);

        return Ok(new
        {
            Total = total, Page = page, PageSize = pageSize,
            Codes = rows.Select(x => new
            {
                x.Id, x.Label, x.PremiumDays, x.IsTestCode, x.CreatedByAdminId,
                x.CreatedAtUtc, x.ExpiresAtUtc, x.RedeemedByUserId,
                x.RedeemedAtUtc, x.RevokedAtUtc, x.CanDelete,
                Status = x.RedeemedAtUtc.HasValue && !x.RedeemedByUserId.HasValue ? "Orphaned" :
                    x.RedeemedAtUtc.HasValue ? "Redeemed" :
                    x.RevokedAtUtc.HasValue ? "Revoked" :
                    x.ExpiresAtUtc <= now ? "Expired" : "Available"
            }).ToList()
        });
    }

    // Never delete a redeemed code still attached to a learner with active Premium.
    // The subscription grant and notifications remain independent audit records.
    private IQueryable<PremiumAccessCode> DeletableCodes(DateTime now) =>
        _db.PremiumAccessCodes.Where(x => x.RedeemedAtUtc == null ||
            x.RedeemedByUserId == null ||
            (x.ExpiresAtUtc <= now &&
             !_db.Users.Any(u => u.Id == x.RedeemedByUserId &&
                u.SubscriptionType.ToLower() == "premium" &&
                (u.PremiumExpiresAtUtc == null || u.PremiumExpiresAtUtc > now))));

    public sealed record DeleteCodesRequest(long[]? Ids, bool Confirm = false, bool CleanupExpired = false, bool CleanupTest = false);

    [HttpPost("admin/premium-codes/delete")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteCodes(DeleteCodesRequest input, CancellationToken ct)
    {
        var admin = await ActiveUserId("Admin", ct);
        if (admin is null) return Forbid();
        var ids = input.Ids?.Distinct().ToArray() ?? Array.Empty<long>();
        if (!input.Confirm || (input.CleanupExpired && input.CleanupTest) ||
            ((input.CleanupExpired || input.CleanupTest) && ids.Length != 0) ||
            (!input.CleanupExpired && !input.CleanupTest && (ids.Length == 0 || ids.Length > 100 || ids.Any(x => x <= 0))))
            return BadRequest(new { Message = "DeletionConfirmationRequired" });

        var now = DateTime.UtcNow;
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var candidates = DeletableCodes(now);
        candidates = input.CleanupExpired
            ? candidates.Where(x => x.ExpiresAtUtc <= now ||
                (x.RedeemedAtUtc != null && x.RedeemedByUserId == null))
            : input.CleanupTest ? candidates.Where(x => x.IsTestCode)
            : candidates.Where(x => ids.Contains(x.Id));
        // A single conditional SQL DELETE keeps eligibility enforcement on the server.
        var deleted = await candidates.ExecuteDeleteAsync(ct);
        if (!input.CleanupExpired && !input.CleanupTest && deleted != ids.Length)
            return Conflict(new { Message = "PremiumCodeDeletionNotAllowed" });
        _db.PlatformActivityEvents.Add(new PlatformActivityEvent
        {
            ActorUserId = admin.Value, ActorRole = "Admin", Action = "PremiumCodesDeleted",
            Resource = "PremiumAccessCode", ResourceId = input.CleanupExpired ? $"expired:{deleted}" : input.CleanupTest ? $"test:{deleted}" : $"selected:{deleted}",
            Origin = "api"
        });
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Ok(new { Deleted = deleted });
    }

    [HttpPut("admin/premium-codes/{id:long}/revoke")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Revoke(long id, CancellationToken ct)
    {
        if (await ActiveUserId("Admin", ct) is null) return Forbid();
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var code = await _db.PremiumAccessCodes
            .FromSqlInterpolated($@"SELECT * FROM ""PremiumAccessCodes"" WHERE ""Id"" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(ct);
        if (code is null) return NotFound(new { Message = "PremiumCodeNotFound" });
        if (code.RedeemedAtUtc.HasValue || code.RevokedAtUtc.HasValue)
            return Conflict(new { Message = "PremiumCodeAlreadyUsedOrRevoked" });
        code.RevokedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    [HttpPost("users/premium-codes/redeem")]
    [Authorize(Roles = "Student")]
    [EnableRateLimiting("premium-code")]
    public async Task<IActionResult> Redeem([FromBody] RedeemCodeRequest? request,
        CancellationToken ct)
    {
        var userId = await ActiveUserId("Student", ct);
        if (userId is null) return Forbid();
        var raw = request?.Code?.Trim().Replace("-", "", StringComparison.Ordinal)
            .Replace(" ", "", StringComparison.Ordinal).ToUpperInvariant() ?? "";
        if (!Regex.IsMatch(raw, "^MW[0-9A-F]{36}$"))
            return BadRequest(new { Message = "InvalidOrUnavailablePremiumCode" });

        var hash = Digest(raw);
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var code = await _db.PremiumAccessCodes
            .FromSqlInterpolated($@"SELECT * FROM ""PremiumAccessCodes"" WHERE ""CodeHash"" = {hash} FOR UPDATE")
            .SingleOrDefaultAsync(ct);
        var now = DateTime.UtcNow;
        if (code is null || code.RevokedAtUtc.HasValue ||
            code.RedeemedAtUtc.HasValue || code.ExpiresAtUtc <= now)
            return BadRequest(new { Message = "InvalidOrUnavailablePremiumCode" });

        // Reuse the same advisory key as manual admin subscription grants.
        await _db.Database.SqlQuery<int>(
                $"SELECT 1 AS \"Value\" FROM pg_advisory_xact_lock({-987654321}, {userId.Value})")
            .SingleAsync(ct);

        var user = await _db.Users.FirstOrDefaultAsync(
            u => u.Id == userId.Value && u.Role == "Student" && u.IsActive, ct);
        if (user is null) return Forbid();

        // Never replace a legacy indefinite Premium grant with an expiry.
        if (PremiumEntitlement.IsActive(user) && user.PremiumExpiresAtUtc is null)
            return Conflict(new { Message = "AlreadyIndefinitePremium" });

        var previousType = user.SubscriptionType;
        var previousExpiry = user.PremiumExpiresAtUtc;
        var start = PremiumEntitlement.IsActive(user) &&
            user.PremiumExpiresAtUtc is not null && user.PremiumExpiresAtUtc > now
                ? user.PremiumExpiresAtUtc.Value : now;
        var newExpiry = start.AddDays(code.PremiumDays);

        user.SubscriptionType = "Premium";
        user.PremiumExpiresAtUtc = newExpiry;
        code.RedeemedByUserId = user.Id;
        code.RedeemedAtUtc = now;

        _db.Set<SubscriptionGrant>().Add(new SubscriptionGrant
        {
            LearnerId = user.Id,
            AdminId = code.CreatedByAdminId,
            PreviousType = previousType,
            NewType = "Premium",
            PreviousExpiresAtUtc = previousExpiry,
            NewExpiresAtUtc = newExpiry,
            Reason = $"Self-redeemed 100% Premium gift code #{code.Id} (issued by admin)",
            ChangedAtUtc = now
        });
        _db.UserNotifications.Add(new UserNotification
        {
            UserId = user.Id,
            Type = "subscription",
            TitleAr = "تم تفعيل هدية Premium",
            TitleEn = "Your Premium gift is active",
            BodyAr = $"تم تفعيل مزايا Premium لمدة {code.PremiumDays} يوماً.",
            BodyEn = $"Premium benefits have been extended by {code.PremiumDays} days.",
            TargetPath = "/dashboard",
            CreatedAtUtc = now
        });

        _emailQueue.AddOptionalNotice(user,previousType=="Premium"&&previousExpiry.HasValue&&previousExpiry>now?"premium-renewed":"premium-granted",now);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        _stream.Notify(user.Id);
        var responseLanguage = DutchContent.EffectiveLanguage(HttpContext, LanguageHelper.GetLanguageFromRequest(Request));
        if (responseLanguage == "nl")
            Response.Headers.ContentLanguage = "nl-NL";
        return Ok(LanguageHelper.SuccessResponse(new
        {
            SubscriptionType = "Premium",
            PremiumExpiresAtUtc = newExpiry,
            GrantedDays = code.PremiumDays
        }, "Success", responseLanguage));
    }

    private static string Digest(string normalized) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
}
