using System.Security.Claims;
using MathWorldAPI.Data;
using MathWorldAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace MathWorldAPI.Services;

/// <summary>
/// Single source of truth for Free/Premium problem-category access.
/// The catalog remains public, but protected problem content must use this service.
/// </summary>
public sealed class ProblemCategoryAccessService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _configuration;

    public ProblemCategoryAccessService(AppDbContext db, IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    public async Task<IReadOnlyList<int>> GetFreeCategoryIdsAsync(
        int stageId, CancellationToken cancellationToken = default)
    {
        var categories = await _db.Categories.AsNoTracking()
            .Where(c => c.StageId == stageId)
            .OrderBy(c => c.Order).ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);
        return ResolveFreeCategoryIds(stageId, categories, null);
    }

    // Only categories with valid, published-skill problem mappings qualify.
    // A selected but invalid/unpublished track must not fall back to stage-wide access.
    public async Task<IReadOnlyList<int>> GetTrackFreeCategoryIdsAsync(
        int trackId, int stageId, bool requirePublished = true, CancellationToken ct = default)
    {
        var links = LearningTrackService.ValidLinksFor(_db)
            .Where(link => link.TrackId == trackId);
        var tracks = _db.LearningTracks.AsNoTracking()
            .Where(track => track.Id == trackId && track.StageId == stageId &&
                (!requirePublished || track.IsPublished));
        // Unique track/category and track/skill keys make the joined link
        // query equivalent to the old EXISTS checks. Deduplicate categories
        // before ordering so the two free slots never depend on problem count.
        var populated = (from link in links
            join track in tracks on link.TrackId equals track.Id
            join category in _db.Categories.AsNoTracking() on link.CategoryId equals category.Id
            where category.StageId == stageId
            select new { category.Id, category.Order }).Distinct();
        return await populated.OrderBy(category => category.Order).ThenBy(category => category.Id)
            .Select(category => category.Id)
            .Take(CategoryAccessPolicy.DefaultFreeCategoriesPerStage)
            .ToListAsync(ct);
    }

    // Legacy selection rows are retained for audit only. The first two
    // categories in editorial order now determine access everywhere.
    public IReadOnlyList<int> ResolveFreeCategoryIds(
        int stageId, IEnumerable<Category> categories, StageFreeCategorySelection? saved)
    {
        return CategoryAccessPolicy.ResolveFreeCategoryIds(categories.Where(c => c.StageId == stageId));
    }

    public Task<bool> WouldReorderChangeImplicitFreeCategoriesAsync(
        int stageId, int categoryId, int proposedOrder, CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    /// <summary>
    /// Null means unrestricted admin access. Empty means no category access.
    /// </summary>
    public async Task<List<int>?> GetAllowedCategoryIdsAsync(
        ClaimsPrincipal principal, CancellationToken cancellationToken = default)
    {
        // Validate the database user before trusting any role claim.
        // A revoked or inactive account must not retain category access.
        if (principal.Identity?.IsAuthenticated == true &&
            string.IsNullOrWhiteSpace(principal.FindFirstValue(ClaimTypes.NameIdentifier)))
            return new List<int>();

        var rawId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(rawId))
        {
            if (!int.TryParse(rawId, out var id) || id <= 0)
                return new List<int>();

            var learner = await _db.Users.AsNoTracking()
                .Where(u => u.Id == id)
                .Select(u => new { u.IsActive, u.Role, u.SubscriptionType,
                    u.PremiumExpiresAtUtc, u.CurrentStageId, u.CurrentTrackId })
                .FirstOrDefaultAsync(cancellationToken);
            if (learner == null || !learner.IsActive ||
                principal.Identity?.IsAuthenticated != true)
                return new List<int>();
            if (principal.Identity?.IsAuthenticated == true &&
                principal.IsInRole("Admin") &&
                string.Equals(learner.Role, "Admin", StringComparison.OrdinalIgnoreCase))
                return null;
            if (!string.Equals(learner.Role, "Student", StringComparison.OrdinalIgnoreCase))
                return new List<int>();

            if (PremiumEntitlement.IsActive(learner.SubscriptionType, learner.PremiumExpiresAtUtc))
                return await _db.Categories.AsNoTracking()
                    .Select(c => c.Id).ToListAsync(cancellationToken);

            if (_configuration.GetValue<bool>("LearningTracks:Enabled") && learner.CurrentTrackId.HasValue)
            {
                if (!learner.CurrentStageId.HasValue) return new List<int>();
                return (await GetTrackFreeCategoryIdsAsync(learner.CurrentTrackId.Value,
                    learner.CurrentStageId.Value, ct: cancellationToken)).ToList();
            }
        }

        // Previously: DISTINCT stages + 2 SQL queries for each of four
        // stages (9 sequential DB round trips for every Free problem read).
        // Now: one category snapshot + one saved-selection snapshot.
        // Never cache eligibility across users, and preserve configured/
        // invalid-selection fail-closed behavior exactly.
        var categories = await _db.Categories.AsNoTracking()
            .OrderBy(c => c.StageId).ThenBy(c => c.Order).ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);
        var allowed = new List<int>();
        foreach (var stage in categories.GroupBy(c => c.StageId))
        {
            allowed.AddRange(ResolveFreeCategoryIds(stage.Key, stage, null));
        }
        return allowed;
    }

    /// <summary>
    /// Fail closed for inconsistent legacy records: a problem must belong to
    /// the same stage as its category before access can be granted.
    /// </summary>
    public async Task<bool> CanReadProblemAsync(
        ClaimsPrincipal principal, int stageId, int categoryId,
        CancellationToken cancellationToken = default)
    {
        if (stageId <= 0 || categoryId <= 0)
            return false;
        var categoryMatchesStage = await _db.Categories.AsNoTracking()
            .AnyAsync(c => c.Id == categoryId && c.StageId == stageId,
                cancellationToken);
        if (!categoryMatchesStage)
            return false;
        // This endpoint checks one known category, not a catalog listing.
        // Keep the same live account checks as GetAllowedCategoryIdsAsync.
        var authenticated = principal.Identity?.IsAuthenticated == true;
        var rawId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (authenticated && string.IsNullOrWhiteSpace(rawId)) return false;
        if (!string.IsNullOrWhiteSpace(rawId))
        {
            if (!authenticated || !int.TryParse(rawId, out var id) || id <= 0)
                return false;
            var learner = await _db.Users.AsNoTracking().Where(u => u.Id == id)
                .Select(u => new { u.IsActive, u.Role, u.SubscriptionType,
                    u.PremiumExpiresAtUtc, u.CurrentStageId, u.CurrentTrackId })
                .FirstOrDefaultAsync(cancellationToken);
            if (learner == null || !learner.IsActive) return false;
            if (principal.IsInRole("Admin") &&
                string.Equals(learner.Role, "Admin", StringComparison.OrdinalIgnoreCase))
                return true;
            if (!string.Equals(learner.Role, "Student", StringComparison.OrdinalIgnoreCase))
                return false;
            // The category was already validated against the requested stage.
            // Premium needs no second catalog query.
            if (PremiumEntitlement.IsActive(learner.SubscriptionType, learner.PremiumExpiresAtUtc))
                return true;
            if (_configuration.GetValue<bool>("LearningTracks:Enabled") && learner.CurrentTrackId.HasValue)
            {
                if (!learner.CurrentStageId.HasValue || learner.CurrentStageId.Value != stageId)
                    return false;
                var free = await GetTrackFreeCategoryIdsAsync(learner.CurrentTrackId.Value,
                    stageId, ct: cancellationToken);
                return free.Contains(categoryId);
            }
        }

        // Anonymous and legacy-stage accounts need only the two free IDs
        // for this category's stage, not all categories in every stage.
        var freeIds = await _db.Categories.AsNoTracking()
            .Where(c => c.StageId == stageId)
            .OrderBy(c => c.Order).ThenBy(c => c.Id)
            .Select(c => c.Id)
            .Take(CategoryAccessPolicy.DefaultFreeCategoriesPerStage)
            .ToListAsync(cancellationToken);
        return freeIds.Contains(categoryId);
    }

    public async Task<bool> CanReadProblemAsync(
        ClaimsPrincipal principal, int categoryId,
        CancellationToken cancellationToken = default)
    {
        var allowed = await GetAllowedCategoryIdsAsync(principal, cancellationToken);
        return allowed == null || allowed.Contains(categoryId);
    }
}
