#!/usr/bin/env python3
"""Source-locked, isolated .NET 10 structural rehearsal. No database/API/credentials.
Usage: python3 qa-rehearse-254-dotnet-offline.py <audit-checkout> <main-checkout> <new-output-dir>
Add --prepare-only to assemble the project even on a machine without .NET.
Main checkout must contain the pinned actual WizardProblemContract.cs.
No NuGet dependencies; restore uses an empty package source list.
The candidate policy tests use synthetic authorizations only; the real bank registry stays empty.
"""
import argparse
import copy
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess

ROOT = "docs/bank-drafts"
OVERLAY = "IMPORT_REHEARSAL_254_CONSOLIDATED_OVERLAY_V5_OFFLINE_20261201.json"
POLICY = "REVIEWED_BANK_OMISSION_POLICY_CANDIDATE_20261201.cs.txt"
PINS = {
    OVERLAY: "1afa0beacdd47dcb36f33fdacf681ec6c154429d",
    POLICY: "b9978d33f8cdb152abf3f6d7cfd9bc9fd71f0f81",
    "Services/WizardProblemContract.cs": "0e1ea6af5d47523ad95256a51d324cf1c7dc291a",
}
def need(condition, message):
    if not condition:
        raise ValueError(message)

def read_blob(path, sha):
    raw = path.read_bytes()
    actual = hashlib.sha1(b"blob " + str(len(raw)).encode() + b"\0" + raw).hexdigest()
    need(actual == sha, f"Source mismatch: {path} (got {actual})")
    return raw

def assemble(audit, main):
    overlay = json.loads(read_blob(audit / ROOT / OVERLAY, PINS[OVERLAY]))
    need(overlay["status"] == "OFFLINE_CONSOLIDATED_REHEARSAL_V5_NOT_AUTHORIZED", "overlay status")
    policy = read_blob(audit / ROOT / POLICY, PINS[POLICY])
    contract = read_blob(main / "Services/WizardProblemContract.cs", PINS["Services/WizardProblemContract.cs"])
    changes = {r["key"]: r for r in overlay["changes"]}
    replacements = {r["ContentKey"]: r for group in overlay["replacementItems"] for r in group["rows"]}
    expected = {r["key"]: r["fields"] for r in overlay["remainingOmissionRows"]}
    need(len(changes) == len(replacements) == 54 and changes.keys() == replacements.keys(), "overlay uniqueness")
    need(len(expected) == 156 and len(overlay["remainingOmissionRows"]) == 156, "omission uniqueness")
    need(sum(len(r["fields"]) for r in changes.values()) == 64, "field count")
    items, seen, applied = [], set(), set()
    for batch in overlay["batches"]:
        source = json.loads(read_blob(audit / batch["sourcePath"], batch["sourceBlob"]))
        request = source["request"]
        need(request["Confirm"] is False and batch["confirm"] is False, "confirm must be false")
        need(0 < len(request["Items"]) == batch["count"] <= 50, "batch limit")
        for original in request["Items"]:
            key = original["ContentKey"]
            need(key not in seen, "duplicate key")
            seen.add(key)
            item = copy.deepcopy(original)
            if key in changes:
                change = changes[key]
                need(change["sourcePath"] == batch["sourcePath"] and change["sourceBlob"] == batch["sourceBlob"], "change lineage")
                for field in change["fields"]:
                    steps = field["path"]
                    flat = ".".join(map(str, steps))
                    allowed = flat in {"Content.Solution.Unit", "Content.Solution.Verification", "Content.Solution.CommonError", "Content.Solution.Substitution", "Content.Question.En", "Content.Hints.1", "Content.Solution.Steps.1"} or (steps == ["Content", "Solution", "Steps", 0] and key == "growth-v121-grade-11-bisector-projection")
                    if len(steps) == 4 and steps[:2] == ["Content", "Options"] and steps[3] == "Reason":
                        allowed = isinstance(steps[2], int) and 0 <= steps[2] < 4 and not original["Content"]["Options"][steps[2]]["IsCorrect"]
                    need(allowed, "unexpected edit")
                    parent = item
                    for step in steps[:-1]:
                        parent = parent[step]
                    need(parent[steps[-1]] == field["before"], "before value mismatch")
                    parent[steps[-1]] = field["after"]
                need(item == replacements[key], "replacement mismatch")
                applied.add(key)
            opts = item["Content"]["Options"]
            original_opts = original["Content"]["Options"]
            core = lambda os: [{k: v for k, v in o.items() if k != "Reason"} for o in os]
            need(core(opts) == core(original_opts) and len(opts) == 4 and sum(o["IsCorrect"] for o in opts) == 1, "option identity changed")
            need(sum(o["Reason"] != old["Reason"] for o, old in zip(opts, original_opts)) == sum(f["path"][:2] == ["Content", "Options"] for f in changes.get(key, {}).get("fields", [])), "unexpected reason change")
            need(item["Content"]["Solution"]["Result"] == original["Content"]["Solution"]["Result"], "result changed")
            for field in ("StageId", "CategoryId", "PrimarySkillId", "SecondarySkillIds", "TrackIds"):
                need(item["Content"][field] == original["Content"][field], "taxonomy changed")
            items.append({"Key": key, "Content": item["Content"], "ExpectedOmissions": expected.get(key, [])})
    need(len(items) == 254 and len(seen) == 254 and applied == changes.keys() and expected.keys() <= seen, "incomplete reconstruction")
    return items, contract, policy

PROGRAM = r'''
using System.Text.Json;
using MathWorldAPI.Services;
using MathSuper.OfflineReview;

if (args.Length != 1) throw new Exception("Specify the local fixture JSON only.");
var fixtures = JsonSerializer.Deserialize<Fixture[]>(File.ReadAllText(args[0]))
    ?? throw new Exception("Invalid fixture JSON");
if (fixtures.Length != 254 || fixtures.Select(x => x.Key).Distinct().Count() != 254)
    throw new Exception("Invalid fixture cardinality");
var results = new List<object>();
var emptyRegistry = new Dictionary<string, ReviewedAuthorization>(StringComparer.Ordinal);
int strictPassed = 0, optionalStructuralPassed = 0, expectedOmissionsMatched = 0;
int emptyRegistryMatchesStrict = 0, mandatoryPairsPassed = 0, roundTrips = 0;
int reservedKeyRejected = 0, optionCount = 0;
foreach (var f in fixtures)
{
    var p = f.Content;
    var strict = WizardProblemContract.Validate(p);
    var optional = WizardProblemContract.Validate(p, allowManual: false, allowOptionalSolutionFields: true);
    var requiredPairs = p.Solution is not null &&
        WizardProblemContract.Pair(p.Solution.Verification, 2000) &&
        WizardProblemContract.Pair(p.Solution.CommonError, 2000);
    // This is a diagnostic of the real optional-mode validator, not a release authorization.
    // The real registry remains empty; never populate it from fixture contents.
    var actual = p.Solution is null ? Omission.None : ReviewedBankOmissionPolicy.Missing(p.Solution);
    var names = new List<string>();
    if (actual.HasFlag(Omission.Formula)) names.Add("FormulaLatex");
    if (actual.HasFlag(Omission.Substitution)) names.Add("Substitution");
    if (actual.HasFlag(Omission.Unit)) names.Add("Unit");
    var omissionsMatch = names.SequenceEqual(f.ExpectedOmissions);
    var empty = ReviewedBankOmissionPolicy.Validate(p, f.Key, emptyRegistry);
    var matchesStrict = empty.SequenceEqual(strict);
    var blocked = ReviewedBankOmissionPolicy.Validate(p, "wizard-" + f.Key, emptyRegistry)
        .Contains("ReservedEditorialImportKey") &&
        ReviewedBankOmissionPolicy.Validate(p, "amend-" + f.Key, emptyRegistry)
        .Contains("ReservedEditorialImportKey");
    var json = WizardProblemContract.Serialize(p);
    var canonicalRoundTrip = WizardProblemContract.Serialize(WizardProblemContract.Read(json)) == json;
    if (strict.Count == 0) strictPassed++;
    if (optional.Count == 0 && requiredPairs) optionalStructuralPassed++;
    if (requiredPairs) mandatoryPairsPassed++;
    if (omissionsMatch) expectedOmissionsMatched++;
    if (matchesStrict) emptyRegistryMatchesStrict++;
    if (blocked) reservedKeyRejected++;
    if (canonicalRoundTrip) roundTrips++;
    optionCount += p.Options?.Length ?? 0;
    results.Add(new {
        f.Key, strict, optional, requiredPairs, omissionsMatch, matchesStrict, blocked, canonicalRoundTrip,
        expectedOmissions = f.ExpectedOmissions, observedOmissions = names
    });
}
var syntheticPassed = false;
string? syntheticError = null;
try { ReviewedBankOmissionPolicyTests.Run(); syntheticPassed = true; }
catch(Exception e) { syntheticError = e.GetType().Name + ": " + e.Message; }
var report = new {
    rows = fixtures.Length, optionCount, strictPassed, optionalStructuralPassed, mandatoryPairsPassed,
    expectedOmissionsMatched, emptyRegistryMatchesStrict, reservedKeyRejected, roundTrips,
    syntheticPassed, syntheticError, realApprovedRows = emptyRegistry.Count,
    // Database, taxonomy resolution, math review, actual HTTP and visual tests are NOT covered.
    results
};
Console.WriteLine("=== OFFLINE REPORT ===");
Console.WriteLine(JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
// Expected 98 strict field-complete rows is a prior offline estimate: report deviations,
// do not suppress a new validator error to force a desired total.
return strictPassed == 98 && optionalStructuralPassed == 254 && mandatoryPairsPassed == 254 &&
    expectedOmissionsMatched == 254 && emptyRegistryMatchesStrict == 254 &&
    reservedKeyRejected == 254 && roundTrips == 254 && optionCount == 1016 &&
    emptyRegistry.Count == 0 && syntheticPassed ? 0 : 1;

internal sealed record Fixture(string Key, WizardProblem Content, string[] ExpectedOmissions);
'''

PROJECT = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <NuGetAudit>false</NuGetAudit>
    <RestoreIgnoreFailedSources>false</RestoreIgnoreFailedSources>
  </PropertyGroup>
</Project>
"""
NUGET = """<?xml version="1.0" encoding="utf-8"?>
<configuration><packageSources><clear /></packageSources></configuration>
"""

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("audit", type=Path)
    parser.add_argument("main", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--prepare-only", action="store_true")
    args = parser.parse_args()
    audit, main_repo, out = args.audit.resolve(), args.main.resolve(), args.output.resolve()
    need(not out.exists(), "Use a new output directory")
    need(audit not in out.parents and main_repo not in out.parents, "Output must be outside either checkout")
    items, contract, policy = assemble(audit, main_repo)
    out.mkdir(parents=False)
    (out / "Contract.cs").write_bytes(contract)
    (out / "Policy.cs").write_bytes(policy)
    (out / "Program.cs").write_text(PROGRAM, encoding="utf-8")
    (out / "Offline.csproj").write_text(PROJECT, encoding="utf-8")
    (out / "NuGet.Config").write_text(NUGET, encoding="utf-8")
    (out / "fixtures.json").write_text(json.dumps(items, ensure_ascii=False), encoding="utf-8")
    print("Prepared local project and 254 fixtures; C# not yet executed.", flush=True)
    if args.prepare_only:
        return 0
    dotnet = shutil.which("dotnet")
    if not dotnet:
        print("BLOCKED: .NET SDK 10 not installed; project retained, no C# test result.")
        return 2
    # Deliberately do not inherit service credentials, DB URLs, or other app env.
    home = out / "dotnet-home"
    home.mkdir()
    env = {"PATH": os.defpath + os.pathsep + str(Path(dotnet).parent),
           "HOME": str(home), "DOTNET_CLI_HOME": str(home), "DOTNET_NOLOGO": "1",
           "DOTNET_CLI_TELEMETRY_OPTOUT": "1", "DOTNET_SKIP_FIRST_TIME_EXPERIENCE": "1",
           "NUGET_PACKAGES": str(out / "nuget"), "DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE": "true"}
    if os.name == "nt":
        for key in ("SystemRoot", "WINDIR", "TEMP", "TMP"):
            if key in os.environ:
                env[key] = os.environ[key]
    def run(command):
        result = subprocess.run(command, cwd=out, env=env, text=True, stdout=subprocess.PIPE,
                                stderr=subprocess.STDOUT, timeout=180, check=False)
        return result
    restore = run([dotnet, "restore", "Offline.csproj", "--configfile", str(out / "NuGet.Config")])
    (out / "restore.log").write_text(restore.stdout, encoding="utf-8")
    if restore.returncode:
        print("BLOCKED: local SDK restore failed; inspect restore.log. No package sources configured.")
        return restore.returncode
    result = run([dotnet, "run", "--project", "Offline.csproj", "--no-restore", "--", str(out / "fixtures.json")])
    (out / "results.log").write_text(result.stdout, encoding="utf-8")
    print(result.stdout)
    return result.returncode

if __name__ == "__main__":
    raise SystemExit(main())
