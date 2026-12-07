using System.Security.Claims;
using MathWorldAPI.Data;
using MathWorldAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace MathWorldAPI.Controllers;

/// <summary>Read-only authorized source for a single-problem document.</summary>
[ApiController]
[Route("api/problems")]
[Authorize(Roles = "Student")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PremiumProblemExportController(
    AppDbContext db, IConfiguration configuration,
    ProblemCategoryAccessService access, LearningTrackService tracks,
    ILogger<PremiumProblemExportController> logger) : ControllerBase
{
    // Expensive rendering is intentionally bounded on the free instance.
    private static readonly SemaphoreSlim RenderSlot = new(1,1);

    [HttpGet("{problemId:int}/export-content")]
    [HttpGet("{problemId:int}/export")]
    [EnableRateLimiting("solution-preview")]
    public async Task<IActionResult> Get(int problemId, [FromQuery] string? language, [FromQuery] string? format, CancellationToken ct)
    {
        if (problemId <= 0 || language is not ("ar" or "en") ||
            (format is not null && format is not ("pdf" or "docx")) ||
            (Request.Path.Value?.EndsWith("/export", StringComparison.OrdinalIgnoreCase) == true && format is null))
            return BadRequest(new { Message = "InvalidExportRequest" });
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) || uid <= 0)
            return Unauthorized();

        var student = await db.Users.AsNoTracking()
            .Where(u => u.Id == uid && u.IsActive && u.Role == "Student")
            .Select(u => new { u.SubscriptionType, u.PremiumExpiresAtUtc })
            .SingleOrDefaultAsync(ct);
        if (student is null || !PremiumEntitlement.IsActive(student.SubscriptionType, student.PremiumExpiresAtUtc))
            return StatusCode(403, new { Message = "PremiumRequired" });

        var problem = await db.Problems.AsNoTracking().Where(p => p.Id == problemId)
            .Select(p => new { p.StageId, p.CategoryId }).SingleOrDefaultAsync(ct);
        if (problem is null) return NotFound(new { Message = "ProblemNotFound" });
        if (!await access.CanReadProblemAsync(User, problem.StageId, problem.CategoryId, ct))
            return StatusCode(403, new { Message = "CategoryLocked" });
        var membership = await tracks.ResolvePracticeAccessAsync(User, problemId, ct);
        if (!membership.Allowed)
            return StatusCode(403, new { Message = "CurrentTrackOnly" });

        var scope = TrackPractice.Scope(configuration, membership.TrackId);
        var ar = language == "ar";
        var progress = TrackPractice.For(db, scope).AsNoTracking();
        // Read the solution only with a correct solve in the current scope.
        // Recheck entitlement in the same query to reject revocation.
        var now = DateTime.UtcNow;
        var source = await db.Problems.AsNoTracking()
            .Where(p => p.Id == problemId && p.StageId == problem.StageId &&
                p.CategoryId == problem.CategoryId &&
                db.Users.Any(u => u.Id == uid && u.IsActive && u.Role == "Student" &&
                    u.SubscriptionType.ToLower() == "premium" &&
                    (u.PremiumExpiresAtUtc == null || u.PremiumExpiresAtUtc > now) &&
                    (membership.TrackId == null || u.CurrentTrackId == membership.TrackId)) &&
                progress.Any(x => x.UserId == uid && x.ProblemId == p.Id &&
                    x.IsSolved && x.IsCorrect && x.Attempts > 0))
            .Select(p => new
            {
                Title = ar ? p.TitleAr : p.TitleEn,
                Question = ar ? p.QuestionTextAr : p.QuestionTextEn,
                Solution = ar ? p.DetailedSolutionAr : p.DetailedSolutionEn,
                Stage = ar ? p.Stage.NameAr : p.Stage.NameEn,
                Category = ar ? p.Category.NameAr : p.Category.NameEn,
                p.Points,p.TitleAr,p.TitleEn,p.QuestionTextAr,p.QuestionTextEn,p.DetailedSolutionAr,p.DetailedSolutionEn,
                Options = p.Options.OrderBy(o => o.Order).ThenBy(o => o.Id)
                    .Select(o => new { o.Id,o.Order,o.LatexCode, o.IsCorrect }).ToList()
            }).SingleOrDefaultAsync(ct);
        if (source is null)
            return StatusCode(403, new { Message = "SolveBeforeSolution" });
        if (string.IsNullOrWhiteSpace(source.Title) ||
            string.IsNullOrWhiteSpace(source.Question) ||
            string.IsNullOrWhiteSpace(source.Solution) ||
            source.Options.Count(o => o.IsCorrect) != 1)
            return Conflict(new { Message = "ExportContentUnavailable" });

        var diagram = await db.ProblemDiagrams.AsNoTracking()
            .Where(d => d.ProblemId == problemId)
            .Select(d => new { d.SchemaVersion, d.DiagramJson, d.AltTextAr, d.AltTextEn })
            .SingleOrDefaultAsync(ct);
        object? scene = null;
        System.Text.Json.JsonElement? geometry = null;
        if (diagram != null)
        {
            if (diagram.SchemaVersion != 1 ||
                !GeometrySceneValidator.TryParseStored(diagram.DiagramJson, diagram.AltTextAr, diagram.AltTextEn, out var parsed))
                return Conflict(new { Message = "ExportDiagramUnavailable" });
            geometry = parsed;
            scene = new {
                schemaVersion = 1, viewport = parsed.GetProperty("viewport"),
                objects = parsed.GetProperty("objects"),
                altTextAr = diagram.AltTextAr, altTextEn = diagram.AltTextEn
            };
        }
        var fingerprint=ProblemVisualReader.ContentFingerprint(source.TitleAr,source.TitleEn,source.QuestionTextAr,source.QuestionTextEn,source.DetailedSolutionAr,source.DetailedSolutionEn,
            source.Options.Select(o=>(o.Id,o.Order,(string?)o.LatexCode,o.IsCorrect)));
        var questionVisual=await ProblemVisualReader.ReadAsync(db,configuration,logger,problemId,"question",language,ct,expectedContentFingerprint:fingerprint);
        var solutionVisual=await ProblemVisualReader.ReadAsync(db,configuration,logger,problemId,"solution",language,ct,expectedContentFingerprint:fingerprint);
        // A document must not silently omit an essential known figure.
        if(configuration.GetValue<bool>("ContentVisuals:Enabled")&&
            ((ProblemVisualCatalog.Contains(problemId,"question")&&questionVisual is null)||(ProblemVisualCatalog.Contains(problemId,"solution")&&solutionVisual is null)))
            return Conflict(new { Message = "ExportDiagramUnavailable" });
        if (format is not null)
        {
            if (!await RenderSlot.WaitAsync(0, ct))
                return StatusCode(429, new { Message = "ExportBusy" });
            try
            {
                var data = new ProblemDocument(source.Title,source.Question,source.Solution,
                    source.Stage,source.Category,source.Points,
                    source.Options.Select(o=>new ProblemDocumentOption(o.LatexCode,o.IsCorrect)).ToArray(),geometry,ar,diagram is null?null:ar?diagram.AltTextAr:diagram.AltTextEn,questionVisual,solutionVisual);
                var bytes = ProblemDocumentExporter.Create(data,format,ct);
                return File(bytes,format=="pdf" ? "application/pdf" :
                    "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                    $"MathSuper-question-{problemId}-{language}.{format}");
            }
            catch (InvalidDataException ex)
            {
                // Exporter failures have fixed internal messages; do not log
                // the question, solution, equation contents or student data.
                logger.LogWarning("Problem export rejected: problem {ProblemId}, language {Language}, format {Format}, reason {Reason}, correlation {CorrelationId}",
                    problemId, language, format, ex.Message, HttpContext.TraceIdentifier);
                return UnprocessableEntity(new { Message = "ExportRenderingUnavailable" });
            }
            finally { RenderSlot.Release(); }
        }
        return Ok(new { Language = language, source.Title, source.Question, source.Solution,
            source.Stage, source.Category, source.Points, Options=source.Options.Select(o=>new{o.LatexCode,o.IsCorrect}), Diagram = scene, QuestionVisual=questionVisual, SolutionVisual=solutionVisual });
    }
}
