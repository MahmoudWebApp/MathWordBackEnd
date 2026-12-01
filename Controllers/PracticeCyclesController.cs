using System.Security.Claims;
using MathWorldAPI.Data;
using MathWorldAPI.Helpers;
using MathWorldAPI.Models;
using MathWorldAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MathWorldAPI.Controllers;

/// <summary>
/// Reset the learner's ACTIVE practice cycle, never their immutable attempt
/// audit or favorites. Scope is one selected stage, topic, solved problem, or accessible solved list.
/// </summary>
[ApiController]
[Route("api/users/practice")]
[Authorize(Roles = "Student")]
public sealed class PracticeCyclesController : ControllerBase
{
    private readonly AppDbContext _db;
    public PracticeCyclesController(AppDbContext db) => _db = db;

    public sealed class ResetPracticeRequest
    {
        public int StageId { get; set; }
        public int? CategoryId { get; set; }
        public int? TrackId { get; set; }
        public int? ProblemId { get; set; }
        public bool SolvedOnly { get; set; }
    }

    [HttpPost("reset")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IActionResult> Reset([FromBody] ResetPracticeRequest? request,
        CancellationToken ct)
    {
        if (request?.SolvedOnly == true || request?.ProblemId != null)
            return Task.FromResult<IActionResult>(BadRequest(new { Message = "InvalidPracticeScope" }));
        return ResetCore(request, ct);
    }

    [HttpPost("reset-solved")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IActionResult> ResetSolved([FromBody] ResetPracticeRequest? request, CancellationToken ct)
    {
        if (request is null || request.CategoryId.HasValue)
            return Task.FromResult<IActionResult>(BadRequest(new { Message = "InvalidPracticeScope" }));
        request.SolvedOnly = true;
        return ResetCore(request, ct);
    }

    private async Task<IActionResult> ResetCore(ResetPracticeRequest? request, CancellationToken ct)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            || userId <= 0) return Unauthorized();

        if (request is null || request.StageId <= 0 ||
            (request.CategoryId.HasValue && request.CategoryId.Value <= 0) || request.TrackId is <=0 ||
            request.ProblemId is <=0 || (request.SolvedOnly && request.CategoryId.HasValue) ||
            (request.ProblemId.HasValue && !request.SolvedOnly))
            return BadRequest(new { Message = "InvalidPracticeScope" });

        var learner = await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId && u.Role == "Student" && u.IsActive)
            .Select(u => new { u.CurrentStageId, u.CurrentTrackId }).FirstOrDefaultAsync(ct);
        if (learner is null) return Unauthorized();
        var activeStage = await LegacyLearningStage.EffectiveIdAsync(
            _db, learner.CurrentStageId, ct);
        if (!activeStage.HasValue || activeStage.Value != request.StageId)
            return StatusCode(StatusCodes.Status403Forbidden,
                new { Message = "CurrentStageOnly" });

        if (request.CategoryId.HasValue &&
            !await _db.Categories.AsNoTracking().AnyAsync(c =>
                c.Id == request.CategoryId.Value && c.StageId == request.StageId, ct))
            return NotFound(new { Message = "CategoryNotInStage" });

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        // Same learner-wide lock as answer submission: reset cannot race a
        // student's answer in another request/API instance.
        await _db.Database.SqlQuery<int>(
            $"SELECT 1 AS \"Value\" FROM pg_advisory_xact_lock({-987654320}, {userId})")
            .SingleAsync(ct);

        // Shared practice uses scope zero even with an active grade. A reset
        // may only mutate the selected grade's exclusive questions; overlapping
        // mappings are rejected atomically below, before any progress changes.
        var tracks=HttpContext.RequestServices.GetRequiredService<LearningTrackService>();
        var latest=await _db.Users.AsNoTracking().SingleAsync(u=>u.Id==userId,ct);
        var latestStage=await LegacyLearningStage.EffectiveIdAsync(_db,latest.CurrentStageId,ct);
        if(!latest.IsActive||latest.Role!="Student"||latestStage!=request.StageId)
            return StatusCode(403,new{Message="CurrentStageOnly"});
        var track=await tracks.ActiveAsync(latest.CurrentStageId,latest.CurrentTrackId,ct);
        var enabled=TrackPractice.Enabled(HttpContext.RequestServices.GetRequiredService<IConfiguration>());
        if(request.TrackId!=track?.Id||(tracks.Enabled&&latest.CurrentTrackId.HasValue&&track==null))
            return Conflict(new{Message="PracticeScopeChanged"});
        var practiceScope=TrackPractice.Scope(HttpContext.RequestServices.GetRequiredService<IConfiguration>(),track?.Id);
        var eligible=track==null?_db.Problems.AsNoTracking().Where(p=>p.StageId==request.StageId&&p.Category.StageId==request.StageId):tracks.ValidProblems(track.Id);
        if(request.CategoryId.HasValue&&!await eligible.AnyAsync(p=>p.CategoryId==request.CategoryId,ct))
            return NotFound(new{Message="CategoryNotInScope"});
        var scope = TrackPractice.For(_db,practiceScope)
            .Where(p => p.UserId == userId &&
                p.Problem.StageId == request.StageId &&
                p.Problem.Category.StageId == request.StageId && eligible.Any(q=>q.Id==p.ProblemId));
        if (request.CategoryId.HasValue)
            scope = scope.Where(p => p.Problem.CategoryId == request.CategoryId.Value);

        var target = request.CategoryId.HasValue
            ? eligible.Where(p => p.CategoryId == request.CategoryId.Value)
            : eligible;
        int[]? freeCategoryIds = null;
        if (!PremiumEntitlement.IsActive(latest.SubscriptionType, latest.PremiumExpiresAtUtc))
        {
            var access = HttpContext.RequestServices.GetRequiredService<ProblemCategoryAccessService>();
            freeCategoryIds = (track == null
                ? await access.GetFreeCategoryIdsAsync(request.StageId, ct)
                : await access.GetTrackFreeCategoryIdsAsync(track.Id, request.StageId, ct: ct)).ToArray();
            if (!request.SolvedOnly && await target.AnyAsync(p => !freeCategoryIds.Contains(p.CategoryId), ct))
                return StatusCode(StatusCodes.Status403Forbidden, new { Message = "PracticeScopeLocked" });
        }
        // Solved-list reset is deliberately limited to currently accessible,
        // solved items in the active grade. Unsolved attempts are untouched.
        if (request.SolvedOnly)
        {
            if (freeCategoryIds != null)
                target = target.Where(p => freeCategoryIds.Contains(p.CategoryId));
            if (request.ProblemId.HasValue)
                target = target.Where(p => p.Id == request.ProblemId.Value);
            scope = scope.Where(p => p.IsSolved && target.Any(q => q.Id == p.ProblemId));
        }
        var rows = await scope.AsNoTracking().Select(p=>new{p.Id,p.ProblemId,p.IsSolved,p.Attempts}).ToListAsync(ct);
        var solvedIds = rows.Where(p => p.IsSolved).Select(p => p.ProblemId).ToArray();
        var attemptedCount = rows.Count(p => p.Attempts > 0);
        if (request.SolvedOnly)
        {
            if (request.ProblemId.HasValue && rows.Count == 0)
                return NotFound(new { Message = "SolvedProblemNotInScope" });
        }
        else
        {
            // Keep the existing completion gate for full category/grade resets.
            var total = await target.CountAsync(ct);
            if (total == 0 || solvedIds.Distinct().Count() != total)
                return Conflict(new { Message = "PracticeScopeIncomplete" });
        }

        // Scope zero is shared across grades. Even a draft or currently invalid
        // mapping may later become visible, so conservatively reject any other
        // track mapping for a row that would actually be reset. Never partially
        // apply a bulk reset, and never move or duplicate legacy progress.
        if (track != null && !enabled && rows.Count > 0)
        {
            var affectedProblems = rows.Select(p => p.ProblemId).Distinct().ToArray();
            if (await _db.LearningTrackProblems.AsNoTracking().AnyAsync(
                l => l.TrackId != track.Id && affectedProblems.Contains(l.ProblemId), ct))
                return Conflict(new { Message = "TrackPracticeCycleRequired" });
        }

        // Update only the selected cycle rows in SQL under the learner lock.
        // Explicit tracking is not necessary and no global favorite/audit
        // column is touched. The transaction rolls everything back on failure.
        var rowIds=rows.Select(p=>p.Id).ToArray();
        if(rowIds.Length>0)
        {
            var changed=await TrackPractice.For(_db,practiceScope)
                .Where(p=>p.UserId==userId&&rowIds.Contains(p.Id))
                .ExecuteUpdateAsync(set=>set
                    .SetProperty(p=>p.IsSolved,false)
                    .SetProperty(p=>p.IsCorrect,false)
                    .SetProperty(p=>p.SelectedOptionId,0)
                    .SetProperty(p=>p.Attempts,0)
                    .SetProperty(p=>p.HintsRevealed,0)
                    .SetProperty(p=>p.TimeSpentSeconds,0)
                    .SetProperty(p=>p.SolvedAt,(DateTime?)null)
                    .SetProperty(p=>p.FirstAttemptCorrect,(bool?)null)
                    .SetProperty(p=>p.FirstSelectedOptionId,(int?)null)
                    .SetProperty(p=>p.FirstAttemptAt,(DateTime?)null)
                    .SetProperty(p=>p.BestTimeSeconds,(int?)null)
                    .SetProperty(p=>p.TotalTimeSpentSeconds,0L)
                    .SetProperty(p=>p.CorrectAttempts,0)
                    .SetProperty(p=>p.IncorrectAttempts,0)
                    .SetProperty(p=>p.MasteryStatus,MasteryStatuses.New)
                    .SetProperty(p=>p.IsInErrorNotebook,false)
                    .SetProperty(p=>p.IsErrorNotebookArchived,false)
                    .SetProperty(p=>p.NextReviewAt,(DateTime?)null)
                    .SetProperty(p=>p.ConsecutiveCorrectReviews,0),ct);
            if(changed!=rowIds.Length)throw new DbUpdateConcurrencyException("Practice cycle rows changed during reset.");
        }

        // SolvedCount tracks currently solved users, not number of attempts.
        // Repeated resets followed by re-solves never inflate it.
        if (solvedIds.Length > 0)
            await _db.Problems.Where(p => solvedIds.Contains(p.Id)&&!_db.UserProgresses.IgnoreQueryFilters().Any(x=>x.UserId==userId&&x.ProblemId==p.Id&&x.PracticeScopeId!=practiceScope&&x.IsSolved))
                .ExecuteUpdateAsync(set => set.SetProperty(p => p.SolvedCount,
                    p => p.SolvedCount > 0 ? p.SolvedCount - 1 : 0), ct);

        var preservedFavorites=await _db.UserProgresses.CountAsync(p=>p.UserId==userId&&p.IsFavorite&&target.Any(q=>q.Id==p.ProblemId)&&(!request.SolvedOnly||solvedIds.Contains(p.ProblemId)),ct);
        await PracticeCycleVersions.RotateAsync(_db,userId,request.StageId,practiceScope,request.CategoryId??0,ct);
        await transaction.CommitAsync(ct);

        return Ok(new
        {
            request.StageId,
            request.CategoryId,
            request.TrackId,
            request.ProblemId,
            request.SolvedOnly,
            ResetProblems = attemptedCount,
            ResetSolved = solvedIds.Length,
            PreservedFavorites = preservedFavorites,
            // Immutable attempts retained for admin audit but not visible in
            // the learner-facing simplified practice UI.
            PracticeCycleReset = true
        });
    }
}
