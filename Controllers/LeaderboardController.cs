using System.Security.Claims;
using MathWorldAPI.Data;
using MathWorldAPI.DTOs;
using MathWorldAPI.Helpers;
using MathWorldAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MathWorldAPI.Controllers
{
    /// <summary>
    /// Stage-scoped rankings based on unique solved questions. Only learners
    /// with an actual solved problem in the requested period are ranked.
    /// Peers receive abbreviated names rather than their full private names.
    /// </summary>
    [ApiController]
    [Route("api")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public sealed class LeaderboardController : ControllerBase
    {
        private readonly AppDbContext _db;
        public LeaderboardController(AppDbContext db) => _db = db;

        [Authorize(Roles = "Student")]
        [HttpGet("legacy/users/leaderboard")]
        public async Task<IActionResult> StudentLeaderboard(
            [FromQuery] int? stageId,
            [FromQuery] string period = "all",
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
                return Unauthorized(Error("Unauthorized", 401));
            var user = await _db.Users.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id && x.Role == "Student" && x.IsActive,
                    cancellationToken);
            if (user == null)
                return NotFound(Error("UserNotFound", 404));
            var chosenStage = stageId ?? user.CurrentStageId;
            if (!chosenStage.HasValue)
                return Conflict(Error("LearningStageRequired", 409));
            if(chosenStage != user.CurrentStageId) return Forbid();
            return await Build(chosenStage.Value, period, page, pageSize, id, false,
                cancellationToken);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("admin/stages/{stageId:int}/leaderboard")]
        public Task<IActionResult> AdminLeaderboard(
            int stageId,
            [FromQuery] string period = "all",
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
            => Build(stageId, period, page, pageSize, null, true, cancellationToken);

        private async Task<IActionResult> Build(
            int stageId, string period, int page, int pageSize,
            int? currentUserId, bool admin, CancellationToken cancellationToken)
        {
            period = (period ?? "all").Trim().ToLowerInvariant();
            if (period != "all" && period != "weekly" && period != "monthly")
                return BadRequest(Error("InvalidLeaderboardPeriod", 400));
            if (page < 1 || pageSize < 1 || page > 1000000)
                return BadRequest(Error("InvalidLeaderboardPagination", 400));
            pageSize = Math.Min(pageSize, 50);

            var stage = await _db.EducationalStages.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == stageId, cancellationToken);
            if (stage == null)
                return NotFound(Error("StageNotFound", 404));

            var usePermanent=HttpContext.RequestServices.GetRequiredService<IConfiguration>()
                .GetValue<bool>("LearningSessions:Enabled");
            var now=DateTime.UtcNow;
            var today = now.Date;
            DateTime? since = period switch
            {
                "weekly" => usePermanent?now.AddDays(-7):today.AddDays(-(((int)today.DayOfWeek + 6) % 7)),
                "monthly" => usePermanent?now.AddDays(-30):new DateTime(today.Year, today.Month, 1, 0, 0, 0,DateTimeKind.Utc),
                _ => null
            };

            // Keep learners with solved history after stage changes, but don't
            // manufacture a ranking position for people with zero solves.
            var members = _db.Users.AsNoTracking().Where(u => u.Role == "Student" &&
                ((admin && !usePermanent) || u.IsActive));
            var ordinary = _db.UserProgresses.AsNoTracking().Where(p =>
                p.IsSolved && p.Problem.StageId == stageId)
                .Select(p=>new{p.UserId,Points=(long)p.Problem.Points,EarnedAt=p.SolvedAt,
                    FirstTry=p.FirstAttemptCorrect==true});
            var permanent = _db.PermanentProblemAchievements.AsNoTracking().Where(a=>a.StageId==stageId)
                .Select(a=>new{a.UserId,Points=(long)a.Points,EarnedAt=(DateTime?)a.EarnedAtUtc,
                    FirstTry=_db.ProblemAttempts.Any(p=>p.UserId==a.UserId&&p.ProblemId==a.ProblemId&&p.IsCorrect&&
                        p.IsOfficial&&p.AttemptNumber==1&&!p.UsedHint&&p.SubmittedAt==a.EarnedAtUtc) ||
                        (from answer in _db.LearningSessionAttempts
                         join session in _db.LearningSessions on answer.SessionId equals session.Id
                         where session.UserId==a.UserId&&answer.ProblemId==a.ProblemId&&answer.IsCorrect&&
                             answer.AttemptNumber==1&&!answer.UsedHint&&answer.SubmittedAtUtc==a.EarnedAtUtc
                         select answer).Any()});
            var solved=usePermanent?permanent:ordinary;
            if (since.HasValue)
                solved = solved.Where(p => p.EarnedAt >= since.Value);

            var scores = members.Select(u => new
            {
                UserId = u.Id,
                FullName = u.FullName,
                u.ShareLeaderboardFullName,
                SolvedProblems = solved.Count(p => p.UserId == u.Id),
                Points = solved.Where(p => p.UserId == u.Id)
                    .Sum(p => (long?)p.Points) ?? 0,
                FirstTryCorrect = solved.Count(p =>
                    p.UserId == u.Id && p.FirstTry)
            });

            var ranked = scores.Where(x => x.SolvedProblems > 0);

            var sorted = ranked
                .OrderByDescending(x => x.SolvedProblems)
                .ThenByDescending(x => x.Points)
                .ThenByDescending(x => x.FirstTryCorrect)
                .ThenBy(x => x.UserId);

            var total = await ranked.CountAsync(cancellationToken);
            var rows = await sorted.Skip((page - 1) * pageSize)
                .Take(pageSize).ToListAsync(cancellationToken);

            int? myRank = null;
            if (currentUserId.HasValue)
            {
                var mine = await ranked.FirstOrDefaultAsync(
                    x => x.UserId == currentUserId.Value, cancellationToken);
                if (mine != null)
                {
                    var ahead = await ranked.CountAsync(x =>
                        x.SolvedProblems > mine.SolvedProblems ||
                        (x.SolvedProblems == mine.SolvedProblems &&
                            x.Points > mine.Points) ||
                        (x.SolvedProblems == mine.SolvedProblems &&
                            x.Points == mine.Points &&
                            x.FirstTryCorrect > mine.FirstTryCorrect) ||
                        (x.SolvedProblems == mine.SolvedProblems &&
                            x.Points == mine.Points &&
                            x.FirstTryCorrect == mine.FirstTryCorrect &&
                            x.UserId < mine.UserId), cancellationToken);
                    myRank = ahead + 1;
                }
            }

            var responseLanguage = DutchContent.EffectiveLanguage(HttpContext, LanguageHelper.GetLanguageFromRequest(Request));
            var result = new LeaderboardDto
            {
                StageId = stage.Id,
                NameAr = stage.NameAr,
                NameEn = stage.NameEn,
                Period = period,
                ScoreBasis = usePermanent ? "PermanentAchievements" : "ActiveProgress",
                Page = page,
                PageSize = pageSize,
                TotalLearners = total,
                MyRank = myRank,
                Entries = rows.Select((row, index) =>
                {
                    var rank = (page - 1) * pageSize + index + 1;
                    var self = currentUserId.HasValue && row.UserId == currentUserId.Value;
                    return new LeaderboardEntryDto
                    {
                        Rank = rank,
                        UserId = admin ? row.UserId : null,
                        DisplayName = admin ? row.FullName :
                            row.ShareLeaderboardFullName && !string.IsNullOrWhiteSpace(row.FullName) ? row.FullName.Trim() :
                            AbbreviatedName(row.FullName, responseLanguage),
                        SolvedProblems = row.SolvedProblems,
                        Points = row.Points,
                        FirstTryCorrect = row.FirstTryCorrect,
                        IsCurrentUser = self
                    };
                }).ToList()
            };
            if (responseLanguage == "nl")
                Response.Headers.ContentLanguage = "nl-NL";
            return Ok(LanguageHelper.SuccessResponse(result, "Success", responseLanguage));
        }

        // Real registered names are represented without exposing the full
        // legal name of another learner (many learners may be minors).
        private static string AbbreviatedName(string? fullName, string language)
        {
            var parts = (fullName ?? string.Empty).Trim().Split(
                (char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return language switch
                {
                    "nl" => DutchSystemCopy.AnonymousLearner,
                    "en" => "Learner",
                    _ => "مشارك"
                };
            if (parts.Length == 1)
                return parts[0];
            return $"{parts[0]} {parts[1][0]}.";
        }

        private ApiResponse<object> Error(string key, int status)
        {
            var responseLanguage = DutchContent.EffectiveLanguage(HttpContext, LanguageHelper.GetLanguageFromRequest(Request));
            if (responseLanguage == "nl")
                Response.Headers.ContentLanguage = "nl-NL";
            return LanguageHelper.ErrorResponse<object>(key, responseLanguage, status);
        }
    }
}
