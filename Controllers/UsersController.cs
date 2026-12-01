// File: MathWorldAPI/Controllers/UsersController.cs

using System.Data;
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
    /// Controller for authenticated user profile, dashboard,
    /// favorites, solved problems, error notebook, and favorite status operations.
    /// متحكم ملف المستخدم ولوحة المعلومات والمفضلة والمسائل المحلولة ودفتر الأخطاء.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<UsersController> _logger;

        /// <summary>
        /// Initializes a new instance of the UsersController.
        /// </summary>
        public UsersController(
            AppDbContext context,
            ILogger<UsersController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Gets unified dashboard data for the current user.
        /// Includes profile, statistics, recent solved problems,
        /// recent favorites, and recent activity.
        /// </summary>
        [Authorize(Roles = "Student")]
        [HttpGet("dashboard")]
        [ProducesResponseType(
            typeof(ApiResponse<UserDashboardDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ApiResponse<UserDashboardDto>),
            StatusCodes.Status404NotFound)]
        public async Task<
            ActionResult<ApiResponse<UserDashboardDto>>> GetDashboard()
        {
            var userId =
                GetUserId();

            var language =
                LanguageHelper.GetLanguageFromRequest(Request);

            var user = await _context.Users
                .AsNoTracking()
                .Where(item => item.Id == userId)
                .Select(item => new { item.Id, item.FullName, item.Email, item.Role,
                    item.SubscriptionType, item.CurrentStageId, item.CurrentTrackId, item.CreatedAt })
                .FirstOrDefaultAsync(HttpContext.RequestAborted);

            if (user == null)
            {
                return NotFound(
                    LanguageHelper.ErrorResponse<UserDashboardDto>(
                        "UserNotFound",
                        language,
                        StatusCodes.Status404NotFound));
            }

            // Dashboard data is scoped to the learner's ACTIVE stage. Stage
            // changes preserve all progress in UserProgresses and attempts.
            var activeStageId = user.CurrentStageId;
            var allowedCategories = await HttpContext.RequestServices
                .GetRequiredService<ProblemCategoryAccessService>()
                .GetAllowedCategoryIdsAsync(User, HttpContext.RequestAborted);

            var tracks=HttpContext.RequestServices.GetRequiredService<LearningTrackService>();
            var activeTrack=await tracks.ActiveAsync(activeStageId,user.CurrentTrackId,HttpContext.RequestAborted);
            var ct = HttpContext.RequestAborted;
            var trackProblemIds = activeTrack is null ? null : await tracks.ValidLinks()
                .Where(link => link.TrackId == activeTrack.Id)
                .Select(link => link.ProblemId)
                .Distinct()
                .ToArrayAsync(ct);
            var practiceScope = TrackPractice.Scope(
                HttpContext.RequestServices.GetRequiredService<IConfiguration>(), activeTrack?.Id);

            // Resolve track membership once so each progress query can use a simple ID filter.
            IQueryable<UserProgress> DashboardProgress(IQueryable<UserProgress> source)
            {
                var query = source.AsNoTracking().Where(progress => progress.UserId == userId);
                if (trackProblemIds is not null)
                    query = query.Where(progress => trackProblemIds.Contains(progress.ProblemId));
                if (activeStageId.HasValue)
                    query = query.Where(progress => progress.Problem.StageId == activeStageId.Value);
                if (allowedCategories is not null)
                    query = query.Where(progress => allowedCategories.Contains(progress.Problem.CategoryId));
                return query;
            }

            var scopedProgress = DashboardProgress(TrackPractice.For(_context, practiceScope))
                .Where(progress => progress.Problem.Category.StageId == progress.Problem.StageId);
            var favorites = DashboardProgress(_context.UserProgresses).Where(progress => progress.IsFavorite);
            var progressCounts = await scopedProgress
                .GroupBy(_ => 1)
                .Select(group => new
                {
                    SolvedCount = group.Count(progress => progress.IsSolved),
                    TotalAttempted = group.Count(progress => progress.Attempts > 0),
                    OfficialCorrect = group.Count(progress => progress.FirstAttemptCorrect == true),
                    TotalPoints = group.Where(progress => progress.IsSolved).Sum(progress => progress.Problem.Points)
                })
                .FirstOrDefaultAsync(ct);

            var solvedCount = progressCounts?.SolvedCount ?? 0;
            var favoriteCount = await favorites.CountAsync(ct);
            var totalAttempted = progressCounts?.TotalAttempted ?? 0;
            var officialCorrectCount = progressCounts?.OfficialCorrect ?? 0;
            var totalPoints = progressCounts?.TotalPoints ?? 0;
            var successRate = totalAttempted > 0
                ? (int)Math.Round(
                    officialCorrectCount / (double)totalAttempted * 100)
                : 0;

            // Only fetch the fields used by dashboard cards, not full
            // question bodies, solutions or editorial data.
            var previews = (IQueryable<UserProgress> query) => query.Select(progress => new
            {
                progress.ProblemId, progress.SolvedAt, progress.LastAttemptAt,
                Preview = new ProblemPreviewDto
                {
                    Id = progress.Problem.Id,
                    Title = language == "en" ? progress.Problem.TitleEn : progress.Problem.TitleAr,
                    StageId = progress.Problem.StageId,
                    StageName = language == "en" ? progress.Problem.Stage.NameEn : progress.Problem.Stage.NameAr,
                    CategoryId = progress.Problem.CategoryId,
                    CategoryName = language == "en" ? progress.Problem.Category.NameEn : progress.Problem.Category.NameAr,
                    Points = progress.Problem.Points,
                    ViewsCount = progress.Problem.ViewsCount,
                    RequiresLogin = true,
                    IsSolved = progress.IsSolved,
                    HasAttempted = progress.Attempts > 0
                }
            });

            var recentSolvedData = await previews(scopedProgress
                .Where(progress => progress.IsSolved)
                .OrderByDescending(progress => progress.SolvedAt)
                .Take(5)).ToListAsync(ct);

            var recentFavoritesData = await previews(favorites
                .Where(progress => progress.Problem.Category.StageId == progress.Problem.StageId)
                .OrderByDescending(progress => progress.LastAttemptAt)
                .Take(5)).ToListAsync(ct);

            // Global favorites and track-specific progress remain separate.
            var favoriteIds = recentFavoritesData.Select(progress => progress.ProblemId).ToArray();
            if (practiceScope != 0 && favoriteIds.Length > 0)
            {
                var favoriteState = await scopedProgress.Where(progress => favoriteIds.Contains(progress.ProblemId))
                    .Select(progress => new { progress.ProblemId, progress.IsSolved, progress.Attempts })
                    .ToDictionaryAsync(progress => progress.ProblemId, ct);
                foreach (var favorite in recentFavoritesData)
                {
                    var state = favoriteState.GetValueOrDefault(favorite.ProblemId);
                    favorite.Preview.IsSolved = state?.IsSolved == true;
                    favorite.Preview.HasAttempted = (state?.Attempts ?? 0) > 0;
                }
            }
            var dashboard =
                new UserDashboardDto
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email,
                    Role = user.Role,
                    SubscriptionType =
                        user.SubscriptionType,
                    CurrentStageId = activeStageId,
                    SolvedProblemsCount =
                        solvedCount,
                    FavoriteProblemsCount =
                        favoriteCount,
                    TotalPoints =
                        totalPoints,
                    SuccessRate =
                        successRate,
                    MemberSince =
                        user.CreatedAt,

                    RecentSolved =
                        recentSolvedData.Take(3).Select(progress => progress.Preview).ToList(),

                    RecentFavorites =
                        recentFavoritesData.Select(progress => progress.Preview).ToList(),

                    RecentActivities =
                        recentSolvedData
                            .Select(progress =>
                                new RecentActivityItemDto
                                {
                                    ProblemId = progress.ProblemId,
                                    Title = progress.Preview.Title,
                                    CategoryName = progress.Preview.CategoryName,

                                    SolvedAt =
                                        progress.SolvedAt
                                        ?? progress.LastAttemptAt
                                })
                            .ToList()
                };

            return Ok(
                LanguageHelper.SuccessResponse(
                    dashboard,
                    "Success",
                    language));
        }

        /// <summary>
        /// Gets the current authenticated user profile.
        /// </summary>
        [MathWorldAPI.Services.SupervisorEndpoint]
        [HttpGet("profile")]
        [ProducesResponseType(
            typeof(ApiResponse<UserProfileDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ApiResponse<UserProfileDto>),
            StatusCodes.Status404NotFound)]
        public async Task<
            ActionResult<ApiResponse<UserProfileDto>>> GetProfile()
        {
            var userId =
                GetUserId();

            var language =
                LanguageHelper.GetLanguageFromRequest(Request);

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(item =>
                    item.Id == userId);

            if (user == null)
            {
                return NotFound(
                    LanguageHelper.ErrorResponse<UserProfileDto>(
                        "UserNotFound",
                        language,
                        StatusCodes.Status404NotFound));
            }

            // UserProgress has a required problem FK. Count and points can
            // share one aggregate while retaining the legacy scope filter.
            var totals = await _context.UserProgresses.AsNoTracking()
                .Where(progress => progress.UserId == userId && progress.IsSolved)
                .GroupBy(_ => 1)
                .Select(g => new { Solved = g.Count(), Points = g.Sum(p => p.Problem.Points) })
                .FirstOrDefaultAsync(HttpContext.RequestAborted);
            var solvedCount = totals?.Solved ?? 0;
            var totalPoints = totals?.Points ?? 0;

            var profile =
                new UserProfileDto
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email,
                    Role = user.Role,
                    SubscriptionType =
                        user.SubscriptionType,
                    CurrentStageId = await LegacyLearningStage.EffectiveIdForUserAsync(
                        _context, user.CurrentStageId, user.CreatedAt, HttpContext.RequestAborted),
                    SolvedProblemsCount =
                        solvedCount,
                    TotalPoints =
                        totalPoints,
                    MemberSince =
                        user.CreatedAt
                };

            return Ok(
                LanguageHelper.SuccessResponse(
                    profile,
                    "Success",
                    language));
        }

        /// <summary>
        /// Toggles or explicitly updates favorite status.
        /// A favorite-only record keeps Attempts equal to zero.
        /// </summary>
        [Authorize(Roles = "Student")]
        [HttpPost("favorite/toggle")]
        [ProducesResponseType(
            typeof(ApiResponse<FavoriteResultDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ApiResponse<FavoriteResultDto>),
            StatusCodes.Status404NotFound)]
        public async Task<
            ActionResult<ApiResponse<FavoriteResultDto>>> ToggleFavorite(
            [FromBody] FavoriteDto dto)
        {
            var userId =
                GetUserId();

            var language =
                LanguageHelper.GetLanguageFromRequest(Request);

            var problemAccess = await _context.Problems.AsNoTracking()
                .Where(problem => problem.Id == dto.ProblemId)
                .Select(problem => new { problem.CategoryId, problem.StageId })
                .FirstOrDefaultAsync();

            var problemExists = problemAccess != null;
            if (problemExists)
            {
                var access = HttpContext.RequestServices
                    .GetRequiredService<ProblemCategoryAccessService>();
                if (!await access.CanReadProblemAsync(User, problemAccess!.StageId, problemAccess.CategoryId,
                    HttpContext.RequestAborted))
                    return StatusCode(StatusCodes.Status403Forbidden,
                        new { Message = "CategoryLocked" });
            }

            if (!problemExists)
            {
                return NotFound(
                    LanguageHelper.ErrorResponse<FavoriteResultDto>(
                        "ProblemNotFound",
                        language,
                        StatusCodes.Status404NotFound));
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var progress =
                    await _context.UserProgresses
                        .FirstOrDefaultAsync(item =>
                            item.UserId == userId &&
                            item.ProblemId == dto.ProblemId);

                var currentValue =
                    progress?.IsFavorite ?? false;

                var targetValue =
                    dto.IsFavorite ?? !currentValue;

                if (progress == null)
                {
                    if (!targetValue)
                    {
                        await transaction.CommitAsync();

                        return Ok(
                            LanguageHelper.SuccessResponse(
                                new FavoriteResultDto
                                {
                                    IsFavorite = false
                                },
                                "RemovedFromFavorites",
                                language));
                    }

                    progress = new UserProgress
                    {
                        UserId = userId,
                        ProblemId = dto.ProblemId,
                        IsFavorite = true,
                        IsSolved = false,
                        IsCorrect = false,
                        Attempts = 0,
                        TimeSpentSeconds = 0,
                        LastAttemptAt =
                            DateTime.UtcNow
                    };

                    _context.UserProgresses.Add(progress);
                }
                else if (!targetValue &&
                         progress.Attempts == 0 && progress.HintsRevealed==0)
                {
                    // Remove empty favorite-only records completely.
                    _context.UserProgresses.Remove(progress);
                }
                else
                {
                    // Preserve attempt and solution information.
                    progress.IsFavorite = targetValue;
                    progress.LastAttemptAt =
                        DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation(
                    "User {UserId} changed favorite status for problem {ProblemId} to {IsFavorite}.",
                    userId,
                    dto.ProblemId,
                    targetValue);

                return Ok(
                    LanguageHelper.SuccessResponse(
                        new FavoriteResultDto
                        {
                            IsFavorite = targetValue
                        },
                        targetValue
                            ? "AddedToFavorites"
                            : "RemovedFromFavorites",
                        language));
            }
            catch (DbUpdateException exception)
            {
                await transaction.RollbackAsync();

                _logger.LogWarning(
                    exception,
                    "Concurrent favorite update detected for user {UserId} and problem {ProblemId}.",
                    userId,
                    dto.ProblemId);

                throw;
            }
        }

        /// <summary>
        /// Gets favorite problems for the current user.
        /// </summary>
        [Authorize(Roles = "Student")]
        [HttpGet("favorites")]
        [ProducesResponseType(
            typeof(ApiResponse<List<ProblemPreviewDto>>),
            StatusCodes.Status200OK)]
        public async Task<
            ActionResult<ApiResponse<List<ProblemPreviewDto>>>> GetFavorites([FromQuery] int page = 1, [FromQuery] int? pageSize = null)
            => await RetryListReadAsync<ProblemPreviewDto>(() => GetFavoritesCore(page, pageSize));

        private async Task<ActionResult<ApiResponse<List<ProblemPreviewDto>>>> GetFavoritesCore(int page,int? pageSize)
        {
            if (page < 1 || page > 10000 || pageSize is < 1 or > 50) return BadRequest();
            var userId =
                GetUserId();

            var language = LanguageHelper.GetLanguageFromRequest(Request);
            var access = await ReadListAccessAsync(userId, legacyFallback: false);
            if (access is null)
                return EmptyProblemList(pageSize, language);
            var activeStageId=access.StageId;
            var allowedCategories=access.Categories;
            var trackId=access.TrackId;
            var validLinks=LearningTrackService.ValidLinksFor(_context);
            var practiceScope=TrackPractice.Scope(HttpContext.RequestServices.GetRequiredService<IConfiguration>(),trackId);
            var scopedProgress=TrackPractice.For(_context,practiceScope);
            var query =
                _context.UserProgresses
                    .AsNoTracking()
                    .Where(progress =>
                        (allowedCategories == null ||
                         allowedCategories.Contains(progress.Problem.CategoryId)) &&
                        progress.Problem.Category.StageId == progress.Problem.StageId &&
                        progress.UserId == userId &&
                        progress.Problem.StageId == activeStageId &&
                        (!trackId.HasValue || validLinks.Any(p=>p.TrackId==trackId && p.ProblemId==progress.ProblemId)) &&
                        progress.IsFavorite)
                    .OrderByDescending(progress =>
                        progress.LastAttemptAt)
                    .ThenBy(progress => progress.ProblemId)
                    .Select(progress =>
                        new ProblemPreviewDto
                        {
                            Id =
                                progress.Problem.Id,

                            Title = language == "en"
                                ? progress.Problem.TitleEn
                                : progress.Problem.TitleAr,

                            StageId =
                                progress.Problem.StageId,

                            StageName = language == "en"
                                ? progress.Problem.Stage.NameEn
                                : progress.Problem.Stage.NameAr,

                            CategoryId =
                                progress.Problem.CategoryId,

                            CategoryName = language == "en"
                                ? progress.Problem.Category.NameEn
                                : progress.Problem.Category.NameAr,

                            Points =
                                progress.Problem.Points,

                            ViewsCount =
                                progress.Problem.ViewsCount,

                            RequiresLogin = true,
                            // Favorites are stored on the unique scope-zero row.
                            // Shared practice can read its flags directly, without
                            // looking up the same progress row twice per favorite.
                            IsSolved = practiceScope==0 ? progress.IsSolved : scopedProgress.Any(p=>p.UserId==userId&&p.ProblemId==progress.ProblemId&&p.IsSolved),
                            HasAttempted = practiceScope==0 ? progress.Attempts>0 : scopedProgress.Any(p=>p.UserId==userId&&p.ProblemId==progress.ProblemId&&p.Attempts>0)
                        })
                    ;
            var favorites = await ReadProblemPageAsync(query,page,pageSize);

            return Ok(
                LanguageHelper.SuccessResponse(
                    favorites,
                    "Success",
                    language));
        }

        /// <summary>
        /// Gets correctly solved problems for the current user.
        /// </summary>
        [Authorize(Roles = "Student")]
        [HttpGet("solved")]
        [ProducesResponseType(
            typeof(ApiResponse<List<ProblemPreviewDto>>),
            StatusCodes.Status200OK)]
        public async Task<
            ActionResult<ApiResponse<List<ProblemPreviewDto>>>> GetSolvedProblems([FromQuery] int page = 1, [FromQuery] int? pageSize = null)
            => await RetryListReadAsync<ProblemPreviewDto>(() => GetSolvedCore(page, pageSize));

        private async Task<ActionResult<ApiResponse<List<ProblemPreviewDto>>>> GetSolvedCore(int page,int? pageSize)
        {
            if (page < 1 || page > 10000 || pageSize is < 1 or > 50) return BadRequest();
            var userId =
                GetUserId();

            var language = LanguageHelper.GetLanguageFromRequest(Request);
            var access = await ReadListAccessAsync(userId, legacyFallback: true);
            if (access is null)
                return EmptyProblemList(pageSize, language);
            var activeStageId=access.StageId;
            var allowedCategories=access.Categories;
            var trackId=access.TrackId;
            var validLinks=LearningTrackService.ValidLinksFor(_context);

            var query =
                TrackPractice.For(_context,TrackPractice.Scope(HttpContext.RequestServices.GetRequiredService<IConfiguration>(),trackId))
                    .AsNoTracking()
                    .Where(progress =>
                        (allowedCategories == null ||
                         allowedCategories.Contains(progress.Problem.CategoryId)) &&
                        progress.Problem.Category.StageId == progress.Problem.StageId &&
                        progress.UserId == userId &&
                        progress.Problem.StageId == activeStageId &&
                        (!trackId.HasValue || validLinks.Any(p=>p.TrackId==trackId && p.ProblemId==progress.ProblemId)) &&
                        progress.IsSolved)
                    .OrderByDescending(progress =>
                        progress.SolvedAt)
                    .ThenBy(progress => progress.ProblemId)
                    .Select(progress =>
                        new ProblemPreviewDto
                        {
                            Id =
                                progress.Problem.Id,

                            Title = language == "en"
                                ? progress.Problem.TitleEn
                                : progress.Problem.TitleAr,

                            StageId =
                                progress.Problem.StageId,

                            StageName = language == "en"
                                ? progress.Problem.Stage.NameEn
                                : progress.Problem.Stage.NameAr,

                            CategoryId =
                                progress.Problem.CategoryId,

                            CategoryName = language == "en"
                                ? progress.Problem.Category.NameEn
                                : progress.Problem.Category.NameAr,

                            Points =
                                progress.Problem.Points,

                            ViewsCount =
                                progress.Problem.ViewsCount,

                            RequiresLogin = true,
                            IsSolved = true,
                            HasAttempted = progress.Attempts > 0
                        })
                    ;
            var solved = await ReadProblemPageAsync(query,page,pageSize);

            return Ok(
                LanguageHelper.SuccessResponse(
                    solved,
                    "Success",
                    language));
        }

        private sealed record ListAccess(int StageId,int? TrackId,int[]? Categories);

        // One fresh account lookup. Premium requires no catalog-ID query:
        // every list row already verifies the category belongs to its stage.
        // Free access still resolves the exact editorial first two topics.
        private async Task<ListAccess?> ReadListAccessAsync(int userId,bool legacyFallback)
        {
            var ct=HttpContext.RequestAborted;
            var learner=await _context.Users.AsNoTracking().Where(u=>u.Id==userId)
                .Select(u=>new {u.IsActive,u.Role,u.SubscriptionType,u.PremiumExpiresAtUtc,
                    u.CurrentStageId,u.CurrentTrackId,u.CreatedAt}).SingleOrDefaultAsync(ct);
            if(learner is null || !learner.IsActive || !string.Equals(learner.Role,"Student",StringComparison.OrdinalIgnoreCase))return null;
            var stageId=legacyFallback
                ? await LegacyLearningStage.EffectiveIdAsync(_context,learner.CurrentStageId,ct)
                : await LegacyLearningStage.EffectiveIdForUserAsync(_context,learner.CurrentStageId,learner.CreatedAt,ct);
            if(!stageId.HasValue)return null;
            var tracks=HttpContext.RequestServices.GetRequiredService<LearningTrackService>();
            int? trackId=null;
            if(tracks.Enabled && learner.CurrentTrackId.HasValue)
            {
                var selected=await tracks.ActiveAsync(learner.CurrentStageId,learner.CurrentTrackId,ct);
                if(selected is null)return null; // never fall back to a broader stage for an invalid selected track
                trackId=selected.Id;
            }
            if(PremiumEntitlement.IsActive(learner.SubscriptionType,learner.PremiumExpiresAtUtc))
                return new ListAccess(stageId.Value,trackId,null);
            var categories=HttpContext.RequestServices.GetRequiredService<ProblemCategoryAccessService>();
            var ids=trackId.HasValue
                ? await categories.GetTrackFreeCategoryIdsAsync(trackId.Value,stageId.Value,ct:ct)
                : await categories.GetFreeCategoryIdsAsync(stageId.Value,ct);
            return new ListAccess(stageId.Value,trackId,ids.ToArray());
        }

        private ActionResult<ApiResponse<List<ProblemPreviewDto>>> EmptyProblemList(int? pageSize,string language)
        {
            if(pageSize.HasValue)Response.Headers["X-Total-Count"]="0";
            return Ok(LanguageHelper.SuccessResponse(new List<ProblemPreviewDto>(),"Success",language));
        }

        private async Task<List<ProblemPreviewDto>> ReadProblemPageAsync(IQueryable<ProblemPreviewDto> query,int page,int? pageSize)
        {
            var ct=HttpContext.RequestAborted;
            if(!pageSize.HasValue)return await query.ToListAsync(ct);
            var offset=(page-1)*pageSize.Value;
            // Most learners have a small list. Read one extra row, count only
            // if there is another page (or the requested page is out of range).
            var rows=await query.Skip(offset).Take(pageSize.Value+1).ToListAsync(ct);
            var total=rows.Count>pageSize.Value || (offset>0 && rows.Count==0)
                ? await query.CountAsync(ct) : offset+rows.Count;
            Response.Headers["X-Total-Count"]=total.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return rows.Take(pageSize.Value).ToList();
        }

        // Aiven terminated an existing read connection (SQLSTATE 57P01).
        // Retry only these read-only actions, once. No global write retry,
        // transaction replay, or extra timeout retry.
        private async Task<ActionResult<ApiResponse<List<T>>>> RetryListReadAsync<T>(
            Func<Task<ActionResult<ApiResponse<List<T>>>>> read)
        {
            try { return await read(); }
            catch(Exception ex) when (!HttpContext.RequestAborted.IsCancellationRequested &&
                IsDatabaseRestart(ex))
            {
                _logger.LogWarning("Retrying read-only learner list after database connection termination.");
                await Task.Delay(200,HttpContext.RequestAborted);
                return await read();
            }
        }

        private static bool IsDatabaseRestart(Exception ex)
        {
            for(Exception? current=ex;current!=null;current=current.InnerException)
                if(current is Npgsql.PostgresException pg && pg.SqlState is "57P01" or "57P02" or "57P03")
                    return true;
            return false;
        }

        /// <summary>
        /// Gets the current student's error notebook problems.
        /// يعيد مسائل دفتر الأخطاء الخاصة بالطالب الحالي.
        /// </summary>
        [Authorize(Roles = "Student")]
        [HttpGet("error-notebook")]
        [ProducesResponseType(
            typeof(ApiResponse<List<ErrorNotebookProblemDto>>),
            StatusCodes.Status200OK)]
        public async Task<
            ActionResult<ApiResponse<List<ErrorNotebookProblemDto>>>>
            GetErrorNotebook(
                [FromQuery] bool includeArchived = false,
                [FromQuery] int? pageSize = null, [FromQuery] int page = 1,
                [FromQuery] int? stageId = null, [FromQuery] bool dueOnly = false,
                [FromQuery] bool includeAllUnsolved = false)
            => await RetryListReadAsync<ErrorNotebookProblemDto>(() => GetErrorNotebookCore(includeArchived,pageSize,page,stageId,dueOnly,includeAllUnsolved));

        private async Task<ActionResult<ApiResponse<List<ErrorNotebookProblemDto>>>> GetErrorNotebookCore(
            bool includeArchived,int? pageSize,int page,int? stageId,bool dueOnly,bool includeAllUnsolved)
        {
            if (page < 1 || page > 10000 || pageSize is < 1 or > 50) return BadRequest();
            var userId =
                GetUserId();

            // Keep the underlying notebook across all stages and tracks.
            // A selected track narrows its active view without deleting errors.
            // Existing stage-only behavior stays unchanged when tracks are disabled.
            var language =
                LanguageHelper.GetLanguageFromRequest(
                    Request);

            // A learner with no matching notebook rows cannot have visible
            // notebook entries in any track or stage. Avoid catalog joins and
            // entitlement queries for this common case, but never mask DB errors.
            var notebookRows = _context.UserProgresses.IgnoreQueryFilters().AsNoTracking()
                .Where(p => p.UserId == userId && p.IsInErrorNotebook);
            if (includeAllUnsolved) notebookRows = notebookRows.Where(p => !p.IsSolved);
            else if (pageSize.HasValue || !includeArchived)
                notebookRows = notebookRows.Where(p => p.IsErrorNotebookArchived == includeArchived);
            if (!await notebookRows.AnyAsync(HttpContext.RequestAborted))
            {
                if (pageSize.HasValue)
                {
                    Response.Headers["X-Total-Count"] = "0";
                    Response.Headers["X-Due-Count"] = "0";
                }
                return Ok(LanguageHelper.SuccessResponse(new List<ErrorNotebookProblemDto>(), "ErrorNotebookRetrieved", language));
            }

            // Modern clients explicitly request their active stage. Reuse the
            // optimized list-access lookup; Premium does not need every catalog ID.
            // Keep the older unscoped API contract for legacy clients.
            int[]? allowedCategories;
            int? activeTrackId;
            if (pageSize.HasValue && stageId.HasValue)
            {
                var access = await ReadListAccessAsync(userId, legacyFallback: false);
                if (access is null || access.StageId != stageId.Value)
                {
                    Response.Headers["X-Total-Count"] = "0";
                    Response.Headers["X-Due-Count"] = "0";
                    return Ok(LanguageHelper.SuccessResponse(new List<ErrorNotebookProblemDto>(), "ErrorNotebookRetrieved", language));
                }
                allowedCategories = access.Categories;
                activeTrackId = access.TrackId;
            }
            else
            {
                allowedCategories = (await HttpContext.RequestServices
                    .GetRequiredService<ProblemCategoryAccessService>()
                    .GetAllowedCategoryIdsAsync(User, HttpContext.RequestAborted))?.ToArray();
                var tracks = HttpContext.RequestServices.GetRequiredService<LearningTrackService>();
                activeTrackId = (await tracks.ActiveForStudentAsync(User,HttpContext.RequestAborted))?.Id;
            }
            var practiceScope=TrackPractice.Scope(HttpContext.RequestServices.GetRequiredService<IConfiguration>(),activeTrackId);
            var query =
                TrackPractice.For(_context,practiceScope)
                    .AsNoTracking()
                    .Where(progress =>
                        (allowedCategories == null ||
                         allowedCategories.Contains(progress.Problem.CategoryId)) &&
                        progress.Problem.Category.StageId == progress.Problem.StageId &&
                        progress.UserId == userId &&
                        progress.IsInErrorNotebook);
            // Same validated track relation, without a second outer Problems query.
            if(activeTrackId.HasValue)
            {
                var trackId=activeTrackId.Value;
                var validLinks=LearningTrackService.ValidLinksFor(_context);
                query=query.Where(p=>validLinks.Any(q=>q.TrackId==trackId&&q.ProblemId==p.ProblemId));
            }

            if (includeAllUnsolved)
            {
                query = query.Where(p => !p.IsSolved);
            }
            else if (!includeArchived)
            {
                query =
                    query.Where(progress =>
                        !progress.IsErrorNotebookArchived);
            }

            if (pageSize.HasValue)
            {
                if (stageId.HasValue) query = query.Where(p => p.Problem.StageId == stageId.Value);
                if (!includeAllUnsolved) query = query.Where(p => p.IsErrorNotebookArchived == includeArchived);
                var now = DateTime.UtcNow;
                var due = query.Where(p => (includeAllUnsolved || !p.IsErrorNotebookArchived) && p.NextReviewAt != null && p.NextReviewAt <= now);
                var counts = await query.GroupBy(_ => 1).Select(g => new
                {
                    Total = g.Count(),
                    Due = g.Count(p => (includeAllUnsolved || !p.IsErrorNotebookArchived) && p.NextReviewAt != null && p.NextReviewAt <= now)
                }).FirstOrDefaultAsync(HttpContext.RequestAborted);
                var dueCount = counts?.Due ?? 0;
                Response.Headers["X-Due-Count"] = dueCount.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (dueOnly) query = due;
                var totalCount = dueOnly ? dueCount : counts?.Total ?? 0;
                Response.Headers["X-Total-Count"] = totalCount.ToString(System.Globalization.CultureInfo.InvariantCulture);
                // No page projection when the exact filtered count proves it empty.
                if (totalCount == 0 || (page - 1) * pageSize.Value >= totalCount)
                    return Ok(LanguageHelper.SuccessResponse(new List<ErrorNotebookProblemDto>(), "ErrorNotebookRetrieved", language));
            }
            var ordered = query
                    .OrderBy(progress =>
                        progress.NextReviewAt == null)
                    .ThenBy(progress =>
                        progress.NextReviewAt)
                    .ThenBy(progress => progress.ProblemId)
                    .Select(progress =>
                        new ErrorNotebookProblemDto
                        {
                            NotebookTrackId = activeTrackId ?? 0,
                            Id =
                                progress.Problem.Id,

                            Title =
                                language == "en"
                                    ? progress.Problem.TitleEn
                                    : progress.Problem.TitleAr,

                            StageId =
                                progress.Problem.StageId,

                            StageName =
                                language == "en"
                                    ? progress.Problem.Stage.NameEn
                                    : progress.Problem.Stage.NameAr,

                            CategoryId =
                                progress.Problem.CategoryId,

                            CategoryName =
                                language == "en"
                                    ? progress.Problem.Category.NameEn
                                    : progress.Problem.Category.NameAr,

                            AttemptCount =
                                progress.Attempts,

                            IncorrectAttempts =
                                progress.IncorrectAttempts,

                            CorrectAttempts =
                                progress.CorrectAttempts,

                            MasteryStatus =
                                progress.MasteryStatus,

                            IsArchived =
                                progress.IsErrorNotebookArchived,

                            NextReviewAt =
                                progress.NextReviewAt,

                            LastAttemptAt =
                                progress.LastAttemptAt
                        });
            if (pageSize.HasValue) ordered = ordered.Skip((page - 1) * pageSize.Value).Take(pageSize.Value);
            var problems = await ordered.ToListAsync(HttpContext.RequestAborted);

            return Ok(
                LanguageHelper.SuccessResponse(
                    problems,
                    "ErrorNotebookRetrieved",
                    language));
        }

        /// <summary>
        /// Archives or restores a problem in the current student's error notebook.
        /// يؤرشف أو يستعيد مسألة في دفتر أخطاء الطالب الحالي.
        /// </summary>
        [Authorize(Roles = "Student")]
        [HttpPut("error-notebook/{problemId:int}/archive")]
        [ProducesResponseType(
            typeof(ApiResponse<ErrorNotebookArchiveResultDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ApiResponse<object>),
            StatusCodes.Status404NotFound)]
        public async Task<
            ActionResult<ApiResponse<ErrorNotebookArchiveResultDto>>>
            SetErrorNotebookArchive(
                int problemId,
                [FromBody] SetErrorNotebookArchiveDto dto)
        {
            var userId =
                GetUserId();

            var language =
                LanguageHelper.GetLanguageFromRequest(
                    Request);

            var access = HttpContext.RequestServices
                .GetRequiredService<ProblemCategoryAccessService>();
            var problemAccess = await _context.Problems.AsNoTracking()
                .Where(p => p.Id == problemId)
                .Select(p => new { p.StageId, p.CategoryId })
                .FirstOrDefaultAsync();
            if (problemAccess == null)
                return NotFound(new { Message = "ProblemNotFound" });
            if (!await access.CanReadProblemAsync(User, problemAccess.StageId, problemAccess.CategoryId,
                HttpContext.RequestAborted))
                return StatusCode(StatusCodes.Status403Forbidden,
                    new { Message = "CategoryLocked" });

            await using var cycleTx=await _context.Database.BeginTransactionAsync(HttpContext.RequestAborted);
            await _context.Database.SqlQuery<int>($"SELECT 1 AS \"Value\" FROM pg_advisory_xact_lock({-987654320}, {userId})").SingleAsync(HttpContext.RequestAborted);
            // Validate the selection from the original notebook row under the same
            // learner lock as grade selection and answer submission.
            var tracks=HttpContext.RequestServices.GetRequiredService<LearningTrackService>();
            var selection=await tracks.ResolvePracticeAccessAsync(User,problemId,HttpContext.RequestAborted);
            if(!selection.Allowed)return StatusCode(403,new{Message="CurrentTrackOnly"});
            var config=HttpContext.RequestServices.GetRequiredService<IConfiguration>();
            var notebookTrackId=selection.TrackId??0;
            if(dto.NotebookTrackId.HasValue?dto.NotebookTrackId.Value!=notebookTrackId:
                TrackPractice.Enabled(config)&&notebookTrackId!=0)
                return Conflict(new{Message="PracticeScopeChanged"});
            var practiceScope=TrackPractice.Scope(config,selection.TrackId);
            var progress =
                await TrackPractice.For(_context,practiceScope).AsTracking()
                    .FirstOrDefaultAsync(progressItem =>
                        progressItem.UserId == userId &&
                        progressItem.ProblemId == problemId &&
                        progressItem.IsInErrorNotebook);

            if (progress == null)
            {
                return NotFound(
                    LanguageHelper.ErrorResponse<
                        ErrorNotebookArchiveResultDto>(
                        "ProblemNotInErrorNotebook",
                        language,
                        StatusCodes.Status404NotFound));
            }

            progress.IsErrorNotebookArchived =
                dto.IsArchived;

            await _context.SaveChangesAsync();
            await cycleTx.CommitAsync(HttpContext.RequestAborted);

            var messageKey =
                dto.IsArchived
                    ? "ProblemArchivedFromErrorNotebook"
                    : "ProblemRestoredToErrorNotebook";

            return Ok(
                LanguageHelper.SuccessResponse(
                    new ErrorNotebookArchiveResultDto
                    {
                        ProblemId =
                            problemId,

                        IsArchived =
                            progress.IsErrorNotebookArchived
                    },
                    messageKey,
                    language));
        }

        /// <summary>
        /// Checks whether a problem is currently in the user's favorites.
        /// </summary>
        [Authorize(Roles = "Student")]
        [HttpGet("favorite/check/{problemId:int}")]
        [ProducesResponseType(
            typeof(ApiResponse<FavoriteCheckDto>),
            StatusCodes.Status200OK)]
        public async Task<
            ActionResult<ApiResponse<FavoriteCheckDto>>> CheckFavorite(
            int problemId)
        {
            var userId =
                GetUserId();

            var language =
                LanguageHelper.GetLanguageFromRequest(Request);

            var access = HttpContext.RequestServices
                .GetRequiredService<ProblemCategoryAccessService>();
            var problemAccess = await _context.Problems.AsNoTracking()
                .Where(p => p.Id == problemId)
                .Select(p => new { p.StageId, p.CategoryId })
                .FirstOrDefaultAsync();
            if (problemAccess == null)
                return NotFound(new { Message = "ProblemNotFound" });
            if (!await access.CanReadProblemAsync(User, problemAccess.StageId, problemAccess.CategoryId,
                HttpContext.RequestAborted))
                return StatusCode(StatusCodes.Status403Forbidden,
                    new { Message = "CategoryLocked" });

            var isFavorite =
                await _context.UserProgresses
                    .AnyAsync(progress =>
                        progress.UserId == userId &&
                        progress.ProblemId == problemId &&
                        progress.IsFavorite);

            return Ok(
                LanguageHelper.SuccessResponse(
                    new FavoriteCheckDto
                    {
                        IsFavorite = isFavorite
                    },
                    "Success",
                    language));
        }

        /// <summary>
        /// Gets the authenticated user ID from JWT claims.
        /// </summary>
        private int GetUserId()
        {
            var value =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (!int.TryParse(
                    value,
                    out var userId))
            {
                throw new UnauthorizedAccessException(
                    "The authenticated user ID is invalid.");
            }

            return userId;
        }

        /// <summary>
        /// Maps a problem entity to a localized problem preview.
        /// </summary>
        private static ProblemPreviewDto MapToProblemPreview(
            MathProblem problem,
            string language,
            bool isSolved,
            bool hasAttempted)
        {
            return new ProblemPreviewDto
            {
                Id = problem.Id,

                Title = language == "en"
                    ? problem.TitleEn
                    : problem.TitleAr,

                StageId = problem.StageId,

                StageName = language == "en"
                    ? problem.Stage.NameEn
                    : problem.Stage.NameAr,

                CategoryId = problem.CategoryId,

                CategoryName = language == "en"
                    ? problem.Category.NameEn
                    : problem.Category.NameAr,

                Points = problem.Points,
                ViewsCount = problem.ViewsCount,
                RequiresLogin = true,
                IsSolved = isSolved,
                HasAttempted = hasAttempted
            };
        }
    }
}