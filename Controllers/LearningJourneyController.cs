using System.Security.Claims;
using MathWorldAPI.Data;
using MathWorldAPI.DTOs;
using MathWorldAPI.Helpers;
using MathWorldAPI.Models;
using MathWorldAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MathWorldAPI.Controllers
{
    /// <summary>
    /// Stage preferences and actual progress. Changing a stage never moves,
    /// resets or deletes any learner attempt or progress record.
    /// </summary>
    [ApiController]
    [Route("api/users")]
    [Authorize(Roles = "Student")]
    public sealed class LearningJourneyController : ControllerBase
    {
        private readonly AppDbContext _context;

        public LearningJourneyController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("learning-stage")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<ActionResult<ApiResponse<LearningStageDto>>> GetLearningStage(
            CancellationToken cancellationToken)
        {
            var user = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == UserId() && u.Role == "Student" && u.IsActive, cancellationToken);

            if (user == null)
                return NotFound(Error<LearningStageDto>("UserNotFound", 404));

            var effectiveId = await LegacyLearningStage.EffectiveIdForUserAsync(
                _context, user.CurrentStageId, user.CreatedAt, cancellationToken);
            if (!effectiveId.HasValue)
                return Ok(Success(new LearningStageDto { StageId = null }));

            var stage = await _context.EducationalStages.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == effectiveId.Value,
                    cancellationToken);
            if (stage == null)
                return NotFound(Error<LearningStageDto>("StageNotFound", 404));

            return Ok(Success(new LearningStageDto
            {
                StageId = stage?.Id,
                NameAr = stage?.NameAr,
                NameEn = stage?.NameEn
            }));
        }

        [HttpPut("learning-stage")]
        public async Task<ActionResult<ApiResponse<LearningStageDto>>> SetLearningStage(
            [FromBody] SelectLearningStageDto dto,
            CancellationToken cancellationToken)
        {
            var stage = await _context.EducationalStages.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == dto.StageId, cancellationToken);
            if (stage == null)
                return NotFound(Error<LearningStageDto>("StageNotFound", 404));

            await using var tx=await _context.Database.BeginTransactionAsync(cancellationToken);
            await _context.Database.SqlQuery<int>($"SELECT 1 AS \"Value\" FROM pg_advisory_xact_lock({-987654320}, {UserId()})").SingleAsync(cancellationToken);
            var user = await _context.Users.FirstOrDefaultAsync(
                u => u.Id == UserId() && u.Role == "Student" && u.IsActive, cancellationToken);
            if (user == null)
                return NotFound(Error<LearningStageDto>("UserNotFound", 404));

            if (user.CurrentStageId != stage.Id)
            {
                user.CurrentStageId = stage.Id;
                user.CurrentTrackId = null;
                await _context.SaveChangesAsync(cancellationToken);
            }

            await tx.CommitAsync(cancellationToken);
            return Ok(Success(new LearningStageDto
            {
                StageId = stage.Id,
                NameAr = stage.NameAr,
                NameEn = stage.NameEn
            }));
        }

        [HttpGet("journey")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<ActionResult<ApiResponse<LearningJourneyDto>>> GetJourney(
            [FromQuery] int? stageId,
            CancellationToken cancellationToken)
        {
            var userId = UserId();
            var user = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId && u.Role == "Student" && u.IsActive, cancellationToken);
            if (user == null)
                return NotFound(Error<LearningJourneyDto>("UserNotFound", 404));

            // Explicit stage query allows looking at previous stage progress.
            var id = stageId ?? await LegacyLearningStage.EffectiveIdForUserAsync(
                _context, user.CurrentStageId, user.CreatedAt, cancellationToken);
            if (!id.HasValue)
                return Conflict(Error<LearningJourneyDto>(
                    "LearningStageRequired", 409));

            var stage = await _context.EducationalStages.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id.Value, cancellationToken);
            if (stage == null)
                return NotFound(Error<LearningJourneyDto>("StageNotFound", 404));

            var tracks = HttpContext.RequestServices.GetRequiredService<LearningTrackService>();
            var track = await tracks.ActiveAsync(stage.Id,user.CurrentTrackId,cancellationToken);
            // Resolve current track membership once for this request. Previously
            // each of categories, inventory, progress and lifetime credit ran the
            // same expensive published-skill join again. Keep the identical
            // ValidLinks eligibility rule and never cache across requests.
            var scoped = _context.Problems.AsNoTracking()
                .Where(p=>p.StageId==stage.Id&&p.Category.StageId==stage.Id);
            var categoriesQuery = _context.Categories.AsNoTracking().Where(c=>c.StageId==stage.Id);
            Dictionary<int,int> inventory;
            if(track is not null)
            {
                var links=await tracks.ValidLinks().Where(l=>l.TrackId==track.Id)
                    .Select(l=>new{l.ProblemId,l.CategoryId}).Distinct().ToListAsync(cancellationToken);
                var problemIds=links.Select(l=>l.ProblemId).ToArray();
                inventory=links.GroupBy(l=>l.CategoryId).ToDictionary(g=>g.Key,g=>g.Count());
                var categoryIds=inventory.Keys.ToArray();
                scoped=scoped.Where(p=>problemIds.Contains(p.Id));
                categoriesQuery=categoriesQuery.Where(c=>categoryIds.Contains(c.Id));
            }
            else
            {
                // Preserve empty legacy categories and the original stage rules.
                inventory=await scoped.GroupBy(p=>p.CategoryId)
                    .Select(g=>new{CategoryId=g.Key,Count=g.Count()})
                    .ToDictionaryAsync(x=>x.CategoryId,x=>x.Count,cancellationToken);
            }
            var categories = await categoriesQuery.OrderBy(c=>c.Order)
                .Select(c=>new{c.Id,c.NameAr,c.NameEn}).ToListAsync(cancellationToken);

            var practiceScope=TrackPractice.Scope(HttpContext.RequestServices.GetRequiredService<IConfiguration>(),track?.Id);
            var progress = await TrackPractice.For(_context,practiceScope).AsNoTracking()
                .Where(p => p.UserId == userId && scoped.Any(q=>q.Id==p.ProblemId))
                .GroupBy(p => p.Problem.CategoryId)
                .Select(g => new
                {
                    CategoryId = g.Key,
                    Attempted = g.Count(p => p.Attempts > 0),
                    Solved = g.Count(p => p.IsSolved),
                    FirstTry = g.Count(p => p.FirstAttemptCorrect == true),
                    Mastered = g.Count(p =>
                        p.MasteryStatus == MasteryStatuses.Mastered),
                    Points = g.Sum(p => p.IsSolved ? p.Problem.Points : 0)
                })
                .ToListAsync(cancellationToken);
            var progressByCategory = progress.ToDictionary(p => p.CategoryId);

            // Lifetime credit is separate from the mutable practice cycle.
            // Scope by current catalog membership, never sum ordinary and
            // session solves (the ledger contains exactly one row per problem).
            var permanent = await _context.PermanentProblemAchievements.AsNoTracking()
                .Where(p => p.UserId == userId && scoped.Any(q=>q.Id==p.ProblemId))
                .GroupBy(p=>p.CategoryId)
                .Select(g=>new{CategoryId=g.Key,Solved=g.Count(),Points=g.Sum(p=>(long)p.Points)})
                .ToDictionaryAsync(x=>x.CategoryId,cancellationToken);

            var access = HttpContext.RequestServices
                .GetRequiredService<ProblemCategoryAccessService>();
            var allowed = await access.GetAllowedCategoryIdsAsync(User, cancellationToken);

            var categoryProgress = categories.Select(category =>
            {
                inventory.TryGetValue(category.Id, out var total);
                progressByCategory.TryGetValue(category.Id, out var stats);
                permanent.TryGetValue(category.Id,out var lifetime);
                var solved = stats?.Solved ?? 0;
                return new StageCategoryProgressDto
                {
                    CategoryId = category.Id,
                    IsLocked = allowed != null && !allowed.Contains(category.Id),
                    NameAr = category.NameAr,
                    NameEn = category.NameEn,
                    TotalProblems = total,
                    AttemptedProblems = stats?.Attempted ?? 0,
                    SolvedProblems = solved,
                    PermanentSolvedProblems = lifetime?.Solved ?? 0,
                    PermanentPoints = lifetime?.Points ?? 0,
                    FirstTryCorrect = stats?.FirstTry ?? 0,
                    MasteredProblems = stats?.Mastered ?? 0,
                    CompletionPercent = total == 0 ? 0 :
                        (int)Math.Round(100.0 * solved / total)
                };
            }).ToList();

            var total = categoryProgress.Sum(c => c.TotalProblems);
            var solvedTotal = categoryProgress.Sum(c => c.SolvedProblems);
            return Ok(Success(new LearningJourneyDto
            {
                StageId = stage.Id,
                TrackId = track?.Id,
                LearningSessionsEnabled = HttpContext.RequestServices.GetRequiredService<IConfiguration>().GetValue<bool>("LearningSessions:Enabled"),
                TrackPracticeIsolationEnabled = TrackPractice.Enabled(HttpContext.RequestServices.GetRequiredService<IConfiguration>()),
                CertificatesEnabled = HttpContext.RequestServices.GetRequiredService<IConfiguration>().GetValue<bool>("Certificates:Enabled"),
                NameAr = track?.NameAr ?? stage.NameAr,
                NameEn = track?.NameEn ?? stage.NameEn,
                TotalProblems = total,
                AttemptedProblems = categoryProgress.Sum(c => c.AttemptedProblems),
                SolvedProblems = solvedTotal,
                FirstTryCorrect = categoryProgress.Sum(c => c.FirstTryCorrect),
                MasteredProblems = categoryProgress.Sum(c => c.MasteredProblems),
                TotalPoints = progress.Sum(p => p.Points),
                PermanentSolvedProblems = categoryProgress.Sum(c=>c.PermanentSolvedProblems),
                PermanentPoints = categoryProgress.Sum(c=>c.PermanentPoints),
                CompletionPercent = total == 0 ? 0 :
                    (int)Math.Round(100.0 * solvedTotal / total),
                Categories = categoryProgress
            }));
        }

        private int UserId()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claim, out var id))
                throw new UnauthorizedAccessException(
                    "Missing authenticated learner ID.");
            return id;
        }

        private ApiResponse<T> Success<T>(T data)
        {
            var responseLanguage = DutchContent.EffectiveLanguage(HttpContext, LanguageHelper.GetLanguageFromRequest(Request));
            if (responseLanguage == "nl")
                Response.Headers.ContentLanguage = "nl-NL";
            return LanguageHelper.SuccessResponse(data, "Success", responseLanguage);
        }

        private ApiResponse<T> Error<T>(string key, int status)
        {
            var responseLanguage = DutchContent.EffectiveLanguage(HttpContext, LanguageHelper.GetLanguageFromRequest(Request));
            if (responseLanguage == "nl")
                Response.Headers.ContentLanguage = "nl-NL";
            return LanguageHelper.ErrorResponse<T>(key, responseLanguage, status);
        }
    }
}
