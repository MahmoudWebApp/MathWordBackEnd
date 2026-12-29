using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using MathWorldAPI.Data;
using MathWorldAPI.DTOs;
using Microsoft.EntityFrameworkCore;

namespace MathWorldAPI.Services;

// Read only after the endpoint has applied its regular visibility and access policy.
// None of the storage records are response DTOs.
internal static class DutchContent
{
    internal static bool Requested(HttpContext context) =>
        context.Items.TryGetValue(typeof(DutchContent), out var value) && value is true;

    internal static string EffectiveLanguage(HttpContext context, string fallbackLanguage) =>
        Requested(context) ? "nl" : fallbackLanguage;

    internal static ProblemVisualDto? Visual(Translation? content, ProblemVisualDto? image) =>
        content is null ? image : content.Describe(image);

    internal sealed record Label(string Name, string? Description);
    internal sealed record Alt(string scope, string locale_ref, string alt_text_source, string alt_text_nl);
    internal sealed record VisualAsset(string SourceArSha256, string SourceEnSha256,
        string Sha256, int Width, int Height, string? PngBase64)
    {
        internal ProblemVisualDto? Resolve(ProblemVisualDto source, string alt)
        {
            // The caller already authorized the source visual and its live source fingerprint.
            // Never substitute a Dutch binary for a changed or unrecognized source.
            var expectedSource = source.Locale switch
            {
                "ar" => SourceArSha256,
                "en" => SourceEnSha256,
                _ => null
            };
            if (expectedSource is null || string.IsNullOrWhiteSpace(alt) || alt.Length > 500)
                return null;

            try
            {
                if (source.PngBase64.Length > 170668 ||
                    !MatchesHash(Convert.FromBase64String(source.PngBase64), expectedSource))
                    return null;
                var encoded = PngBase64 ?? source.PngBase64;
                if (encoded.Length > 170668 || Width is < 1 or > 2048 || Height is < 1 or > 2048)
                    return null;
                var bytes = Convert.FromBase64String(encoded);
                if (bytes.Length is < 33 or > 128000 ||
                    !bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ||
                    !bytes.AsSpan(12, 4).SequenceEqual("IHDR"u8) ||
                    BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4)) != Width ||
                    BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4)) != Height ||
                    !MatchesHash(bytes, Sha256))
                    return null;
                return source with { Locale = "nl", PngBase64 = encoded, AltText = alt, Width = Width, Height = Height };
            }
            catch (FormatException)
            {
                return null;
            }
        }

        private static bool MatchesHash(byte[] bytes, string? expected) =>
            string.Equals(Convert.ToHexString(SHA256.HashData(bytes)), expected, StringComparison.OrdinalIgnoreCase);
    }

    internal sealed record Translation(string Title, string Question, string Solution,
        Dictionary<int,string> Options, Alt[] Alt, string[] ImageFlags,
        Dictionary<string, VisualAsset>? Visuals = null)
    {
        internal ProblemVisualDto? Describe(ProblemVisualDto? image)
        {
            if (image is null) return null;
            var text = Alt?.FirstOrDefault(a => a.scope == image.Scope &&
                a.locale_ref == image.Locale && a.alt_text_source == image.AltText);
            if (Visuals?.TryGetValue(image.Scope, out var visual) == true)
                return visual?.Resolve(image, text?.alt_text_nl?.Trim() ?? "");
            return string.IsNullOrWhiteSpace(text?.alt_text_nl)
                ? image : image with { AltText = text.alt_text_nl.Trim() };
        }
    }

    private sealed record Entry<T>(int Id, T? Value);

    internal static Dictionary<int, T> ParseEntries<T>(IEnumerable<string> rows)
    {
        var result = new Dictionary<int, T>();
        foreach (var row in rows)
        {
            var item = JsonSerializer.Deserialize<Entry<T>>(row);
            if (item is null || item.Value is null) continue;

            if (item.Value is string text && string.IsNullOrWhiteSpace(text)) continue;
            if (item.Value is Label label && string.IsNullOrWhiteSpace(label.Name)) continue;

            var value = item.Value is Translation translation
                ? (T)(object)(translation with
                {
                    Options = translation.Options ?? new(),
                    Alt = translation.Alt ?? Array.Empty<Alt>(),
                    ImageFlags = translation.ImageFlags ?? Array.Empty<string>()
                })
                : item.Value;

            result.Add(item.Id, value);
        }

        return result;
    }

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
        return ParseEntries<T>(rows);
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

