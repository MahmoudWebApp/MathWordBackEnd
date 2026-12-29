using System.Text.Json;
using MathWorldAPI.Data;
using MathWorldAPI.DTOs;
using Microsoft.EntityFrameworkCore;

namespace MathWorldAPI.Services;

// Read only after the endpoint has applied its regular visibility and access policy.
// None of the storage records are response DTOs.
internal static class DutchContent
{
    internal static bool Requested(HttpContext context) => context.Items.ContainsKey(typeof(DutchContent));
    internal static ProblemVisualDto? Visual(Translation? content, ProblemVisualDto? image) =>
        content?.Describe(image) ?? image;

    internal sealed record Label(string Name, string? Description);
    internal sealed record Alt(string scope, string locale_ref, string alt_text_source, string alt_text_nl);
    internal sealed record Translation(string Title, string Question, string Solution,
        Dictionary<int,string> Options, Alt[] Alt, string[] ImageFlags)
    {
        internal ProblemVisualDto? Describe(ProblemVisualDto? image)
        {
            if (image is null) return null;
            var text = Alt.FirstOrDefault(a => a.scope == image.Scope &&
                a.locale_ref == image.Locale && a.alt_text_source == image.AltText);
            return string.IsNullOrWhiteSpace(text?.alt_text_nl)
                ? image : image with { AltText = text.alt_text_nl };
        }
    }

    private sealed record Entry<T>(int Id, T Value);

    private static async Task<Dictionary<int,T>> Read<T>(HttpContext context, AppDbContext db,
        string kind, int[] ids, bool titlesOnly = false)
    {
        if (!Requested(context) || ids.Length == 0) return new();
        var rows = await db.Database.SqlQuery<string>($"""
            SELECT jsonb_build_object('Id', id, 'Value',
                CASE WHEN {titlesOnly} THEN payload->'Title' ELSE payload END)::text AS "Value"
            FROM mathsuper_nl.approved_content
            WHERE kind = {kind} AND id = ANY({ids})
            """).ToListAsync(context.RequestAborted);
        return rows.Select(row => JsonSerializer.Deserialize<Entry<T>>(row)!)
            .ToDictionary(item => item.Id, item => item.Value);
    }

    internal static Task<Dictionary<int,Label>> Labels(HttpContext context, AppDbContext db,
        string kind, IEnumerable<int> ids) =>
        Read<Label>(context, db, kind, ids.Distinct().ToArray());

    internal static Task<Dictionary<int,string>> Titles(HttpContext context, AppDbContext db,
        IEnumerable<int> ids) =>
        Read<string>(context, db, "Problems", ids.Distinct().ToArray(), true);

    internal static async Task<Translation?> Problem(HttpContext context, AppDbContext db, int id)
    {
        var items = await Read<Translation>(context, db, "Problems", [id]);
        return items.GetValueOrDefault(id);
    }
}
