#!/usr/bin/env python3
"""Local-only review exports for P1-01; no server, DB, upload or publish."""
import argparse
import csv
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
from xml.sax.saxutils import escape

KEYS = (
    "v94-perimeter-square", "v94-score-reconstruction", "v96-mean-transfer",
    "v99-paired-altitudes", "v101-noon-turn", "v101-bent-cord",
    "v101-bookends", "v102-decimal-slip", "v102-count-by-mass",
    "v102-capacity-bound",
)
ASSEMBLER = "docs/bank-drafts/qa-assemble-goal1-closeout.py"
ASSEMBLER_BLOB = "77ff9aa9c0fc5476f3a00ee38242456640a71c00"
CANDIDATE_EXPORTER_BLOB = "bd9c8d675f15bafa568ab590faa1d5179a22ac4d"
BASE_BLOBS = {
    "Services/ProblemDocumentExporter.cs": "5aa87ae51e739bc27d424f34156dd9d1dfc9f42b",
    "Services/GeometrySceneValidator.cs": "1e507ca6df4fa46fb391454f62c49ccd5e13c734",
    "Services/WizardProblemContract.cs": "0e1ea6af5d47523ad95256a51d324cf1c7dc291a",
    "Services/PremiumAnalyticsPdfExporter.cs": "bb5718e976a98e9bb603d4fe384addeb0a98e2be",
    "MathWorldAPI.csproj": "9a25928f3e3611007c994be95a19e42598f29747",
}
HARNESS = r'''
using System.IO.Compression;
using System.Text.Json;
using System.Xml.Linq;
using MathWorldAPI.Services;

if (args.Length is not (2 or 3)) throw new Exception("fixture and output required");
var data = JsonSerializer.Deserialize<Fixture[]>(File.ReadAllText(args[0])) ?? throw new Exception("fixture");
if(data.Length != 10 || data.Select(x=>x.Key).Distinct().Count()!=10 ||
   data.Any(x=>x.ExpectedOmissions.Length!=0 || x.Content.Options?.Count()!=4))
    throw new Exception("fixture selection");
var results = new List<object>();
int failed=0;
foreach(var row in data)
{
    var p=row.Content;
    foreach(var ar in new[]{true,false})
    {
        string L(BilingualText? t)=>ar?t?.Ar??"":t?.En??"";
        var language=ar?"ar":"en";
        var document=new ProblemDocument(L(p.Title),L(p.Question),
            WizardProblemContract.FlatSolution(p.Solution!,ar),
            ar?"مرحلة اختبار":"Fixture stage",ar?"فئة اختبار":"Fixture category",p.Points,
            p.Options!.Select(o=>new ProblemDocumentOption(o.LatexCode,o.IsCorrect)).ToArray(),null,ar,null);
        foreach(var format in new[]{"pdf","docx"})
        {
            var name=row.Key+"-"+language+"."+format;
            try
            {
                var bytes=ProblemDocumentExporter.Create(document,format,CancellationToken.None);
                if(bytes.Length<1000)throw new InvalidDataException("Output too small");
                if(format=="pdf")
                {
                    if(!bytes.AsSpan().StartsWith("%PDF-"u8))throw new InvalidDataException("PDF signature");
                }
                else
                {
                    using var zip=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read);
                    var entry=zip.GetEntry("word/document.xml")??throw new InvalidDataException("Word document");
                    using var stream=entry.Open();
                    var xml=XDocument.Load(stream);
                    XNamespace w="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
                    if(xml.Root?.Name!=w+"document" || xml.Descendants(w+"bidi").Any()!=ar)
                        throw new InvalidDataException("Word structure/direction");
                    if (args.Length == 3)
                    {
                        if (ar && xml.Descendants(w+"pPr").Any(pr =>
                            pr.Element(w+"bidi") != null &&
                            (string?)pr.Element(w+"jc")?.Attribute(w+"val") is not ("start" or "center")))
                            throw new InvalidDataException("RTL paragraph logical alignment");
                        if (row.Key is "v94-perimeter-square" or "v96-mean-transfer" or "v99-paired-altitudes")
                        {
                            if (!xml.Descendants(w+"p").Any(paragraph =>
                                paragraph.Element(w+"pPr")?.Element(w+"shd") == null &&
                                paragraph.Elements(w+"r").Any(run => run.Element(w+"drawing") != null) &&
                                paragraph.Elements(w+"r").Any(run =>
                                    !string.IsNullOrWhiteSpace((string?)run.Element(w+"t")))))
                                throw new InvalidDataException("Inline formula not in prose paragraph");
                        }
                    }
                }
                File.WriteAllBytes(Path.Combine(args[1],name),bytes);
                results.Add(new{key=row.Key,language,format,file=name,ok=true,size=bytes.Length});
            }
            catch(Exception e)
            {
                failed++;
                results.Add(new{key=row.Key,language,format,file=name,ok=false,errorType=e.GetType().Name});
            }
        }
    }
}
File.WriteAllText(Path.Combine(args[1],"generation-results.json"),
    JsonSerializer.Serialize(new{expected=40,failed,visualInspectionCompleted=false,results},
    new JsonSerializerOptions{WriteIndented=true}));
return failed==0&&results.Count==40?0:1;
internal sealed record Fixture(string Key,WizardProblem Content,string[] ExpectedOmissions);
'''

def blob(path):
    raw = path.read_bytes()
    return hashlib.sha1(b"blob " + str(len(raw)).encode() + b"\0" + raw).hexdigest()


def require(condition, message):
    if not condition:
        raise ValueError(message)


def select(audit):
    path = audit / ASSEMBLER
    require(blob(path) == ASSEMBLER_BLOB, "Assembler source drift")
    spec = importlib.util.spec_from_file_location("pinned_closeout", path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    requests, fixtures, visuals = module.assemble(audit)
    request = requests["P1-01"]
    require(request["Confirm"] is False, "Unexpected confirmation")
    require(tuple(r["ContentKey"] for r in request["Items"]) == KEYS, "P1-01 key drift")
    by_key = {r["Key"]: r for r in fixtures}
    selected = [by_key[k] for k in KEYS]
    require(all(r["ExpectedOmissions"] == [] and len(r["Content"]["Options"]) == 4
                for r in selected), "P1-01 contract drift")
    visual_keys = {r["draftKey"] for r in visuals["questionFixtures"] + visuals["solutionHolds"]}
    require(not visual_keys.intersection(KEYS), "Unexpected visual dependency")
    return selected


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--audit", required=True, type=Path)
    parser.add_argument("--base", required=True, type=Path, help="Local checkout with pinned real exporter")
    parser.add_argument("--output", required=True, type=Path, help="New directory outside both repositories")
    parser.add_argument("--candidate", action="store_true", help="Require the pinned isolated exporter layout patch and additional Word structural checks")
    parser.add_argument("--prepare-only", action="store_true", help="Validate sources and select 10 fixtures without .NET")
    args = parser.parse_args()
    audit, base, output = (p.resolve() for p in (args.audit, args.base, args.output))
    require(audit != base, "Separate checkouts required")
    require(not any(output == p or p in output.parents for p in (audit, base)),
            "Keep review outputs outside both repositories")
    require(not output.exists(), "Use a new output directory")
    for path, expected in BASE_BLOBS.items():
        if args.candidate and path == "Services/ProblemDocumentExporter.cs":
            expected = CANDIDATE_EXPORTER_BLOB
        require(blob(base / path) == expected, "Exporter dependency drift: " + path)
    selected = select(audit)
    if args.prepare_only:
        print("PASS: 10 pinned text fixtures; no generation, no human acceptance")
        return
    dotnet = shutil.which("dotnet")
    require(dotnet is not None, ".NET 10 SDK required; no export generated")
    output.mkdir(mode=0o700, parents=True, exist_ok=False)
    with tempfile.TemporaryDirectory(prefix="mathsuper-p1-review-") as directory:
        work = Path(directory)
        fixture = work / "fixtures.json"
        fixture.write_text(json.dumps(selected, ensure_ascii=False), encoding="utf-8")
        (work / "Program.cs").write_text(HARNESS, encoding="utf-8")
        project = work / "ExportHarness.csproj"
        reference = escape(str(base / "MathWorldAPI.csproj"), {'"': '&quot;'})
        project.write_text(
            '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>'
            '<OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework>'
            '<ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable>'
            '</PropertyGroup><ItemGroup><ProjectReference Include="' + reference +
            '"/></ItemGroup></Project>', encoding="utf-8")
        # No production credentials/configuration are inherited. Restore contacts only NuGet;
        # the executable is the console harness, never the web application.
        # Windows SDK/NuGet also need OS installation paths and AppData paths.
        # Keep a strict allowlist; create fresh profile/cache locations instead
        # of inheriting user NuGet settings, credentials or application secrets.
        allowed = ("PATH", "SYSTEMROOT", "WINDIR", "SYSTEMDRIVE", "COMSPEC",
                   "PROGRAMFILES", "PROGRAMFILES(X86)", "PROGRAMW6432",
                   "COMMONPROGRAMFILES", "COMMONPROGRAMFILES(X86)", "COMMONPROGRAMW6432",
                   "PROGRAMDATA", "ALLUSERSPROFILE", "PATHEXT", "OS",
                   "PROCESSOR_ARCHITECTURE", "PROCESSOR_ARCHITEW6432",
                   "DOTNET_ROOT", "DOTNET_ROOT(x86)", "DOTNET_ROOT(X86)", "DOTNET_ROOT_X64", "DOTNET_ROOT_X86")
        env = {k: os.environ[k] for k in allowed if k in os.environ}
        for name, relative in {
            "APPDATA": "AppData/Roaming", "LOCALAPPDATA": "AppData/Local",
            "TEMP": "tmp", "TMP": "tmp", "NUGET_PACKAGES": "nuget/packages",
            "NUGET_HTTP_CACHE_PATH": "nuget/http-cache",
            "NUGET_PLUGINS_CACHE_PATH": "nuget/plugins-cache",
            "NUGET_SCRATCH": "nuget/scratch",
        }.items():
            directory_path = work / relative
            directory_path.mkdir(parents=True, exist_ok=True)
            env[name] = str(directory_path)
        env.update(HOME=str(work), USERPROFILE=str(work), DOTNET_CLI_HOME=str(work),
                   DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1",
                   DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE="true",
                   DOTNET_SKIP_FIRST_TIME_EXPERIENCE="1",
                   MSBUILDDISABLENODEREUSE="1")
        if os.name == "nt":
            env["HOMEDRIVE"] = work.drive
            env["HOMEPATH"] = str(work)[len(work.drive):]
        config = work / "NuGet.Config"
        config.write_text('<?xml version="1.0" encoding="utf-8"?>'
                          '<configuration><packageSources><clear/>'
                          '<add key="nuget.org" value="https://api.nuget.org/v3/index.json"/>'
                          '</packageSources></configuration>', encoding="utf-8")
        def run(*command):
            subprocess.run([dotnet, *command], cwd=work, env=env, check=True)
        run("restore", str(project), "--configfile", str(config), "--disable-build-servers")
        run("build", str(project), "--configuration", "Release", "--no-restore",
            "--disable-build-servers", "-p:UseSharedCompilation=false")
        run(str(work / "bin/Release/net10.0/ExportHarness.dll"), str(fixture), str(output),
            *(["candidate"] if args.candidate else []))
    report = json.loads((output / "generation-results.json").read_text(encoding="utf-8"))
    expected = {(k, lang, fmt) for k in KEYS for lang in ("ar", "en") for fmt in ("pdf", "docx")}
    results = report["results"]
    require(len(results) == 40 and report["failed"] == 0 and
            {(r["key"], r["language"], r["format"]) for r in results} == expected,
            "Incomplete export report")
    require(all(r["ok"] and (output / r["file"]).is_file() for r in results), "Missing documents")
    with (output / "human-visual-review.csv").open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow(["key", "language", "format", "file", "layout", "math", "direction",
                         "readability", "decision", "reviewer", "date", "notes"])
        for r in results:
            writer.writerow([r["key"], r["language"], r["format"], r["file"]] + ["PENDING"]*5 + [""]*3)
    print("PASS: 20 PDF + 20 Word generated locally; human visual inspection still PENDING")


if __name__ == "__main__":
    main()
