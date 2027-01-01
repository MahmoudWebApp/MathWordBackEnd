using MathWorldAPI.Data;
using MathWorldAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MathWorldAPI.Controllers;

// This is a read-only catalog preview. It deliberately never creates a
// LearningTrack selection, changes practice scopes, or returns problem content.
[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DutchCurriculumPreviewController(AppDbContext db, IConfiguration configuration) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("api/nl-curriculum/preview")]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        // Both flags default off. Locale must have been resolved by LanguageMiddleware.
        if (!DutchContent.Requested(HttpContext) ||
            !configuration.GetValue<bool>("DutchContent:CurriculumPreviewEnabled"))
            return NotFound();

        try
        {
            var json = await db.Database.SqlQueryRaw<string>(CatalogSql).SingleAsync(ct);
            Response.Headers.ContentLanguage = "nl-NL";
            return Content(json, "application/json");
        }
        catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
        {
            // A QA deployment without the private view is unavailable, not a reason
            // to query the shared original catalog. Do not disclose DB internals.
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { Message = "DutchCurriculumPreviewUnavailable" });
        }
    }

    // No caller input, no raw data payload, and all counts come from one snapshot.
    internal const string CatalogSql = """
        WITH eligible AS MATERIALIZED (
          SELECT track_code, problem_id, stage_id, category_id, skill_id, order_tier,
                 track_name_nl, track_sort, category_name_nl
          FROM mathsuper_nl.curriculum_catalog_v060
        ), category_counts AS (
          SELECT track_code, category_id, category_name_nl,
                 count(*)::int AS problems, count(DISTINCT skill_id)::int AS skills
          FROM eligible GROUP BY track_code, category_id, category_name_nl
        ), track_counts AS (
          SELECT track_code, stage_id, track_name_nl, track_sort, count(*)::int AS problems,
                 count(DISTINCT skill_id)::int AS skills,
                 count(*) FILTER(WHERE order_tier=1)::int AS extension
          FROM eligible GROUP BY track_code, stage_id, track_name_nl, track_sort
        )
        SELECT jsonb_build_object(
          'Version','nl-curriculum-v060',
          'PreviewOnly',true,
          'DistinctProblemsCount',(SELECT count(DISTINCT problem_id)::int FROM eligible),
          'Items',coalesce((
            SELECT jsonb_agg(jsonb_build_object(
              'Code',t.track_code,'StageId',t.stage_id,'NameNl',t.track_name_nl,
              'ProblemsCount',t.problems,'SkillsCount',t.skills,'ExtensionProblemsCount',t.extension,
              'Categories',coalesce((SELECT jsonb_agg(jsonb_build_object(
                'Id',c.category_id,'NameNl',c.category_name_nl,'ProblemsCount',c.problems,'SkillsCount',c.skills
              ) ORDER BY c.category_name_nl,c.category_id) FROM category_counts c WHERE c.track_code=t.track_code),'[]'::jsonb)
            ) ORDER BY t.track_sort,t.track_code)
            FROM track_counts t
          ),'[]'::jsonb)
        )::text AS "Value"
        """;
}
