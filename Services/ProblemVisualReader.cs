using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using MathWorldAPI.Models;
using System.Security.Cryptography;
using MathWorldAPI.Data;
using MathWorldAPI.DTOs;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MathWorldAPI.Services;

// No HTTP route, no public static files, no asset URL. The caller must enforce
// the existing question/solution reveal decision before invoking this reader.
public static class ProblemVisualReader
{
    private static string Hash(string? value) => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(value ?? ""))).ToLowerInvariant();
    // Bind the image to the exact content already authorized for this response,
    // not merely to the current database row with the same problem ID.
    internal static string ContentFingerprint(MathProblem p) => ContentFingerprint(p.TitleAr,p.TitleEn,p.QuestionTextAr,p.QuestionTextEn,p.DetailedSolutionAr,p.DetailedSolutionEn,
        p.Options.Select(o=>(o.Id,o.Order,(string?)o.LatexCode,o.IsCorrect)));
    internal static string ContentFingerprint(string? ta,string? te,string? qa,string? qe,string? sa,string? se,
        IEnumerable<(int Id,int Order,string? Latex,bool Correct)> options) => Hash(string.Join(":",Hash(ta),Hash(te),Hash(qa),Hash(qe),Hash(sa),Hash(se),
        string.Join(",",options.OrderBy(o=>o.Order).ThenBy(o=>o.Id).Select(o=>o.Order.ToString(CultureInfo.InvariantCulture)+":"+Hash(o.Latex)+":"+(o.Correct?"1":"0")))));
    // Exam snapshots store their own display order. A shuffled old snapshot
    // may not use an A–D-labelled image from a different ordering.
    internal static string QuestionFingerprint(string? ta,string? te,string? qa,string? qe,
        IEnumerable<(int Id,string? Latex,bool Correct)> options) => Hash(string.Join(":",Hash(ta),Hash(te),Hash(qa),Hash(qe),
        string.Join(",",options.Select(o=>o.Id.ToString(CultureInfo.InvariantCulture)+":"+Hash(o.Latex)+":"+(o.Correct?"1":"0")))));
    public static async Task<ProblemVisualDto?> ReadAsync(AppDbContext db,
        IConfiguration config, ILogger logger, int problemId, string scope,
        string language, CancellationToken ct, string? expectedContentFingerprint = null, string? expectedQuestionFingerprint = null)
    {
        if (!config.GetValue<bool>("ContentVisuals:Enabled") ||
            !ProblemVisualCatalog.Contains(problemId, scope)) return null;
        var locale = language == "en" ? "en" : "ar";
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            // Separate pooled connection: a missing optional visual must never
            // poison the answer transaction or turn a committed answer into an error.
            var cs = db.Database.GetConnectionString();
            if (string.IsNullOrEmpty(cs)) return null;
            await using var connection = new NpgsqlConnection(cs);
            await connection.OpenAsync(deadline.Token);
            await using var command = connection.CreateCommand();
            command.CommandTimeout = 3;
            command.CommandText = """
                SELECT a."Png",a."Sha256",a."AltText",a."Width",a."Height"
                FROM "ProblemVisualAssets" a JOIN "Problems" p ON p."Id"=a."ProblemId"
                WHERE a."ProblemId"=@id AND a."Scope"=@scope AND a."Locale"=@locale
                  AND (@expectedContent = '' OR a."ContentFingerprint"=@expectedContent)
                  AND (@expectedQuestion = '' OR @expectedQuestion=md5(concat_ws(':',
                    md5(coalesce(p."TitleAr",'')),md5(coalesce(p."TitleEn",'')),
                    md5(coalesce(p."QuestionTextAr",'')),md5(coalesce(p."QuestionTextEn",'')),
                    coalesce((SELECT string_agg(o."Id"::text||':'||md5(coalesce(o."LatexCode",''))||':'||
                      CASE WHEN o."IsCorrect" THEN '1' ELSE '0' END, ',' ORDER BY o."Order",o."Id")
                      FROM "QuestionOptions" o WHERE o."ProblemId"=p."Id"),''))))
                  AND a."ContentFingerprint"=md5(concat_ws(':',
                    md5(coalesce(p."TitleAr",'')),md5(coalesce(p."TitleEn",'')),
                    md5(coalesce(p."QuestionTextAr",'')),md5(coalesce(p."QuestionTextEn",'')),
                    md5(coalesce(p."DetailedSolutionAr",'')),md5(coalesce(p."DetailedSolutionEn",'')),
                    coalesce((SELECT string_agg(o."Order"::text||':'||md5(coalesce(o."LatexCode",''))||':'||
                      CASE WHEN o."IsCorrect" THEN '1' ELSE '0' END, ',' ORDER BY o."Order",o."Id")
                      FROM "QuestionOptions" o WHERE o."ProblemId"=p."Id"),'')))
                """;
            command.Parameters.AddWithValue("id", problemId);
            command.Parameters.AddWithValue("scope", scope);
            command.Parameters.AddWithValue("locale", locale);
            command.Parameters.AddWithValue("expectedContent", expectedContentFingerprint ?? "");
            command.Parameters.AddWithValue("expectedQuestion", expectedQuestionFingerprint ?? "");
            await using var reader = await command.ExecuteReaderAsync(deadline.Token);
            if (!await reader.ReadAsync(deadline.Token)) return null;
            var bytes = reader.GetFieldValue<byte[]>(0);
            var hash = reader.GetString(1);
            var alt = reader.GetString(2);
            var width = reader.GetInt32(3);
            var height = reader.GetInt32(4);
            if (bytes.Length < 33 || bytes.Length > 128000 ||
                width < 1 || width > 2048 || height < 1 || height > 2048 ||
                !bytes.AsSpan(0,8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10}) ||
                !bytes.AsSpan(12,4).SequenceEqual("IHDR"u8) ||
                BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16,4)) != width ||
                BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20,4)) != height ||
                string.IsNullOrWhiteSpace(alt) || alt.Length > 500 ||
                !string.Equals(Convert.ToHexString(SHA256.HashData(bytes)),hash,StringComparison.OrdinalIgnoreCase))
                return null;
            return new ProblemVisualDto(problemId,scope,locale,Convert.ToBase64String(bytes),alt,width,height);
        }
        catch (Exception ex) when (ex is NpgsqlException or TimeoutException or OperationCanceledException or InvalidOperationException)
        {
            // Do not log the asset, SQL payload, connection string or exception details.
            logger.LogWarning("Optional problem visual unavailable for {ProblemId} ({Scope}).",problemId,scope);
            return null;
        }
    }
}
