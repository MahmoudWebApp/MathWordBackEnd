using System.Security.Cryptography;
using System.Text;
using MathWorldAPI.Data;
using MathWorldAPI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

// Synthetic fixture only. No connection strings from environment or args.
const string cs = "Host=127.0.0.1;Port=55432;Database=visual_contract_ci;Username=postgres;Password=visual-contract-ci-only;SSL Mode=Disable";
const int id = 5;
var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jR2QAAAAASUVORK5CYII=");
string Hash(string s) => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(s))).ToLowerInvariant();
string fingerprint = Hash(string.Join(":", new[]{"اختبار","Fixture","واحد زائد واحد","One plus one","اثنان","Two"}.Select(Hash).Append("1:"+Hash("2")+":1,2:"+Hash("3")+":0")));
string questionFp = Hash(string.Join(":",new[]{"اختبار","Fixture","واحد زائد واحد","One plus one"}.Select(Hash).Append("101:"+Hash("2")+":1,102:"+Hash("3")+":0")));
string shuffledFp = Hash(string.Join(":",new[]{"اختبار","Fixture","واحد زائد واحد","One plus one"}.Select(Hash).Append("102:"+Hash("3")+":0,101:"+Hash("2")+":1")));
await using var connection = new NpgsqlConnection(cs);
await connection.OpenAsync();
async Task Execute(string sql, params (string Name,object Value)[] args) {
    await using var cmd = new NpgsqlCommand(sql, connection);
    foreach(var a in args) cmd.Parameters.AddWithValue(a.Name,a.Value);
    await cmd.ExecuteNonQueryAsync();
}
await using(var guard = new NpgsqlCommand("SELECT current_database()='visual_contract_ci' AND NOT EXISTS (SELECT 1 FROM pg_tables WHERE schemaname='public')",connection)){
    if ((bool?)await guard.ExecuteScalarAsync()!=true) throw new Exception("Fresh synthetic database required");
}
await Execute("""
CREATE TABLE "Problems" ("Id" int PRIMARY KEY,"TitleAr" text,"TitleEn" text,"QuestionTextAr" text,"QuestionTextEn" text,"DetailedSolutionAr" text,"DetailedSolutionEn" text);
CREATE TABLE "QuestionOptions" ("Id" int PRIMARY KEY,"ProblemId" int REFERENCES "Problems","Order" int,"LatexCode" text,"IsCorrect" bool);
CREATE TABLE "ProblemVisualAssets" ("ProblemId" int REFERENCES "Problems","Scope" text,"Locale" text,"Png" bytea,"Sha256" text,"AltText" text,"Width" int,"Height" int,"ContentFingerprint" text,PRIMARY KEY("ProblemId","Scope","Locale"));
INSERT INTO "Problems" VALUES (5,'اختبار','Fixture','واحد زائد واحد','One plus one','اثنان','Two');
INSERT INTO "QuestionOptions" VALUES (101,5,1,'2',true),(102,5,2,'3',false);
""");
var sha=Convert.ToHexString(SHA256.HashData(png)).ToLowerInvariant();
foreach (var scope in new[]{"question","solution"})
foreach (var locale in new[]{"ar","en"})
    await Execute("""INSERT INTO "ProblemVisualAssets" VALUES (5,@scope,@locale,@png,@sha,@alt,1,1,@fp)""",
        ("scope",scope),("locale",locale),("png",png),("sha",sha),("alt",scope+"-"+locale),("fp",fingerprint));

await using var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(cs).Options);
var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"ContentVisuals:Enabled","true"}}).Build();
var logger=NullLogger.Instance;
int checks=0;
void Check(bool ok,string label){if(!ok) throw new Exception("FAILED: "+label);checks++;Console.WriteLine("PASS: "+label);}
async Task<MathWorldAPI.DTOs.ProblemVisualDto?> Read(string scope="question",string locale="en",string? content=null,string? question=null,int problem=id)
    => await ProblemVisualReader.ReadAsync(db,config,logger,problem,scope,locale,CancellationToken.None,content,question);
foreach (var scope in new[]{"question","solution"})
foreach (var locale in new[]{"ar","en"}){
    var v=await Read(scope,locale,fingerprint);
    Check(v is not null && v.ProblemId==id && v.Scope==scope && v.Locale==locale && v.AltText==scope+"-"+locale && v.Width==1 && v.Height==1 && Convert.FromBase64String(v.PngBase64).SequenceEqual(png),scope+"/"+locale+" exact DTO");
}
Check(await Read(question:questionFp)!=null,"matching exam snapshot");
Check(await Read(question:shuffledFp)==null,"shuffled exam snapshot rejected");
Check(await Read("solution",content:new string('0',32))==null,"stale authorized solution fingerprint rejected");
Check(await Read("bogus")==null,"unknown scope rejected");
Check(await Read(problem:int.MaxValue)==null,"unknown catalog ID rejected");
config["ContentVisuals:Enabled"]="false";
Check(await Read("solution")==null && await Read()==null,"feature flag disabled for both scopes");
config["ContentVisuals:Enabled"]="true";
await Execute("""UPDATE "Problems" SET "DetailedSolutionEn"='changed' WHERE "Id"=5""");
Check(await Read("solution")==null && await Read()==null,"changed solution invalidates both content-bound assets");
await Execute("""UPDATE "Problems" SET "DetailedSolutionEn"='Two' WHERE "Id"=5""");
await Execute("""UPDATE "QuestionOptions" SET "Order"=3-"Order" WHERE "ProblemId"=5""");
Check(await Read()==null && await Read("solution")==null,"changed option order invalidates assets");
await Execute("""UPDATE "QuestionOptions" SET "Order"=3-"Order" WHERE "ProblemId"=5""");
await Execute("""UPDATE "ProblemVisualAssets" SET "Sha256"='bad' WHERE "Scope"='solution' AND "Locale"='en'""");
Check(await Read("solution")==null && await Read("solution","ar")!=null,"bad checksum fails only affected locale");
await Execute("""UPDATE "ProblemVisualAssets" SET "Sha256"=@sha,"Width"=2 WHERE "Scope"='solution' AND "Locale"='en'""",("sha",sha));
Check(await Read("solution")==null,"incorrect IHDR metadata rejected");
await Execute("""UPDATE "ProblemVisualAssets" SET "Width"=1,"AltText"=' ' WHERE "Scope"='solution' AND "Locale"='en'""");
Check(await Read("solution")==null,"blank accessibility text rejected");
await Execute("""UPDATE "ProblemVisualAssets" SET "AltText"='solution-en' WHERE "Scope"='solution' AND "Locale"='en'""");
Check(await Read("solution")!=null,"valid asset restored");
Console.WriteLine($"VISUAL_READER_SYNTHETIC_POSTGRES_PASS: {checks} checks. NOT bank rehearsal or release approval.");
