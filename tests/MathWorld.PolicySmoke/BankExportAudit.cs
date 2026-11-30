using System.Data;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using MathWorldAPI.Services;
using Npgsql;

internal static class BankExportAudit
{
    // Explicit, local opt-in. Never run this mode in normal CI or use a
    // production writer. No personal data, credentials or solution text in logs.
    internal static async Task<int> RunAsync()
    {
        var connectionString=Environment.GetEnvironmentVariable("MATHSUPER_EXPORT_AUDIT_CONNECTION");
        if(string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine("Set MATHSUPER_EXPORT_AUDIT_CONNECTION to an authorized read-only PostgreSQL connection.");
            return 2;
        }
        var documents=new List<(int Id, ProblemDocument Document)>();
        var invalid=new HashSet<int>();
        var builder=new NpgsqlConnectionStringBuilder(connectionString){Pooling=false,CommandTimeout=60};
        await using(var db=new NpgsqlConnection(builder.ConnectionString))
        {
            await db.OpenAsync();
            await using var tx=await db.BeginTransactionAsync(IsolationLevel.RepeatableRead);
            await using(var readOnly=new NpgsqlCommand("SET TRANSACTION READ ONLY",db,tx))
                await readOnly.ExecuteNonQueryAsync();
            const string sql="""
                SELECT p."Id", p."TitleAr", p."TitleEn", p."QuestionTextAr", p."QuestionTextEn",
                       p."DetailedSolutionAr", p."DetailedSolutionEn", s."NameAr", s."NameEn",
                       c."NameAr", c."NameEn", p."Points",
                       COALESCE((SELECT jsonb_agg(jsonb_build_object('Latex',o."LatexCode",'Correct',o."IsCorrect")
                              ORDER BY o."Order",o."Id") FROM "QuestionOptions" o WHERE o."ProblemId"=p."Id"),'[]'::jsonb)::text,
                       d."DiagramJson",d."AltTextAr",d."AltTextEn",d."SchemaVersion"
                FROM "Problems" p
                LEFT JOIN "EducationalStages" s ON s."Id"=p."StageId"
                LEFT JOIN "Categories" c ON c."Id"=p."CategoryId"
                LEFT JOIN "ProblemDiagrams" d ON d."ProblemId"=p."Id"
                ORDER BY p."Id"
                """;
            await using(var command=new NpgsqlCommand(sql,db,tx))
            await using(var reader=await command.ExecuteReaderAsync())
            {
                while(await reader.ReadAsync())
                {
                    var id=reader.GetInt32(0);
                    string Text(int index)=>reader.IsDBNull(index)?"":reader.GetString(index);
                    var options=JsonSerializer.Deserialize<ProblemDocumentOption[]>(Text(12))??[];
                    JsonElement? geometry=null;
                    if(!reader.IsDBNull(13))
                    {
                        if(reader.IsDBNull(16)||reader.GetInt32(16)!=1||
                            !GeometrySceneValidator.TryParseStored(Text(13),Text(14),Text(15),out var scene))
                        {
                            invalid.Add(id);
                            Console.WriteLine($"FAIL problem={id} code=InvalidGeometry");
                            continue;
                        }
                        geometry=scene;
                    }
                    if(options.Length!=4||options.Count(x=>x.Correct)!=1||
                       Enumerable.Range(1,10).Any(i=>string.IsNullOrWhiteSpace(Text(i))))
                    {
                        invalid.Add(id);
                        Console.WriteLine($"FAIL problem={id} code=InvalidContent");
                        continue;
                    }
                    foreach(var ar in new[]{true,false})
                        documents.Add((id,new ProblemDocument(Text(ar?1:2),Text(ar?3:4),Text(ar?5:6),
                            Text(ar?7:8),Text(ar?9:10),reader.GetInt32(11),options,geometry,ar,
                            geometry.HasValue?Text(ar?14:15):null)));
                }
            }
            await tx.RollbackAsync();
        }
        // Render after the connection is closed; one serial job, no load
        // on production HTTP requests and no files or content uploaded.
        var passed=0;var failed=0;var failedProblems=new HashSet<int>(invalid);
        foreach(var (id,document) in documents)
        foreach(var format in new[]{"pdf","docx"})
        {
            try
            {
                var bytes=ProblemDocumentExporter.Create(document,format,CancellationToken.None);
                if(format=="pdf")
                {
                    if(bytes.Length<100||Encoding.ASCII.GetString(bytes,0,5)!="%PDF-")
                        throw new InvalidDataException("Invalid PDF");
                }
                else
                {
                    using var archive=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read);
                    using var xmlStream=(archive.GetEntry("word/document.xml")??
                        throw new InvalidDataException("Missing document")).Open();
                    var xml=XDocument.Load(xmlStream);
                    if(xml.Root==null||archive.GetEntry("[Content_Types].xml")==null)
                        throw new InvalidDataException("Invalid Word package");
                }
                passed++;
            }
            catch(Exception ex)
            {
                failed++;failedProblems.Add(id);
                Console.WriteLine($"FAIL problem={id} language={(document.Arabic?"ar":"en")} format={format} type={ex.GetType().Name}");
            }
        }
        Console.WriteLine($"Bank export audit: problems={documents.Count/2+invalid.Count} passed={passed} failed={failed} invalid={invalid.Count} affected={failedProblems.Count}");
        return failedProblems.Count==0?0:1;
    }
}
