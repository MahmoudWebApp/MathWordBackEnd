#!/usr/bin/env python3
"""CI-only adapter and HTTP tests for the source-locked reviewed-bank candidate.
The real registry stays empty in the committed candidate. ONLY the ephemeral
checkout gets a single fixed synthetic approval, generated from test-authored
content, never from a request, bank fixture, or real review.
"""
import base64
import copy
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys

KEY = "ci-reviewed-bank-synthetic-one"
RETIRED_KEY = "ci-reviewed-bank-synthetic-retired"
SKILL = "ci-reviewed-bank-synthetic-skill"
TRACK = "ci-reviewed-bank-synthetic-track"
ID = 910001
def pair(ar, en):
    return {"Ar": ar, "En": en}

# Fixed test content, independent of all real bank rows.
CONTENT = {
    "StageId": 1, "CategoryId": ID, "PrimarySkillId": ID,
    "SecondarySkillIds": [], "TrackIds": [ID], "DifficultyLevel": 1, "Points": 10,
    "Title": pair("جمع تجريبي", "Synthetic addition"),
    "Question": pair("ما ناتج ٢ + ٣ في اختبار اعتماد البنك؟", "What is 2 + 3 in the reviewed-bank test?"),
    "Options": [
        {"LatexCode": str(n), "IsCorrect": n == 5,
         "ErrorType": "" if n == 5 else "arithmetic",
         "Reason": None if n == 5 else pair("خطأ في الجمع", "Addition error")}
        for n in (4, 5, 6, 7)],
    "Hints": [pair("ابدأ بالعدد ٢", "Start at two"), pair("أضف ثلاثة", "Add three")],
    "Solution": {"Idea": pair("نجمع العددين", "Add the numbers"), "FormulaLatex": "2+3",
        "Steps": [pair("أضف ثلاثة إلى اثنين", "Add three to two")],
        "Substitution": pair("٢ + ٣", "2 + 3"), "Result": pair("٥", "5"),
        "Unit": pair("", ""), "Verification": pair("٥ - ٣ = ٢", "5 - 3 = 2"),
        "CommonError": pair("الخلط بين الجمع والطرح", "Confusing addition with subtraction")}
}
def blob(raw):
    return hashlib.sha1(b"blob "+str(len(raw)).encode()+b"\0"+raw).hexdigest()

def prepare(audit, base):
    assert os.getenv("GITHUB_ACTIONS") == "true"
    assert audit.name=="audit" and base.name=="base" and audit.parent==base.parent
    manifest = audit/"docs/bank-drafts/QA_REVIEWED_BANK_HTTP_INTEGRATION_CANDIDATE_20261201.json"
    raw = manifest.read_bytes()
    assert blob(raw) == "ef93bfdabd19f06daa8f45fe32d28535ec1d186b"
    d = json.loads(raw)
    assert d["summary"]["realApprovedRows"] == 0
    assert len(d["controllerReplacements"]) == 8
    for dep in d["dependencies"]:
        path=dep["path"]
        if path.startswith("docs/"):
            raw=(audit/path).read_bytes()
        else:
            raw=subprocess.check_output(["git","show","HEAD:"+path],cwd=base)
        assert blob(raw)==dep["blob"],path
    controller=base/"Controllers/EditorialProblemsController.cs"
    original=controller.read_text(encoding="utf-8")
    patched=original
    for change in d["controllerReplacements"]:
        assert patched.count(change["before"])==1
        patched=patched.replace(change["before"],change["after"],1)
    reverse=patched
    for change in reversed(d["controllerReplacements"]):
        assert reverse.count(change["after"])==1
        reverse=reverse.replace(change["after"],change["before"],1)
    assert reverse==original
    # Copy the two exact candidate service files to the temporary checkout.
    files={f["path"]:f["content"] for f in d["additionalFiles"]}
    assert set(files)=={"Services/ReviewedBankOmissionPolicy.cs","Services/ReviewedBankImportRegistry.cs"}
    for path in files:
        assert not (base/path).exists()
    empty="new Dictionary<string,ReviewedBankEntry>(StringComparer.Ordinal)"
    registry=files["Services/ReviewedBankImportRegistry.cs"]
    assert registry.count(empty)==1 and "ci-reviewed-bank-synthetic" not in registry
    # The committed file is still empty. Instrument THIS COPY with exactly one
    # fixed synthetic registration, using the actual canonical C# serializer.
    encoded=base64.b64encode(json.dumps(CONTENT,ensure_ascii=False,separators=(",",":")).encode()).decode()
    init='new Dictionary<string,ReviewedBankEntry>(StringComparer.Ordinal) { ["'+KEY+'"] = SyntheticEntry() }'
    registry=registry.replace(empty,init,1)
    retired_empty="Array.Empty<string>().ToFrozenSet(StringComparer.Ordinal)"
    assert registry.count(retired_empty)==1
    registry=registry.replace(retired_empty, 'new[] { "'+RETIRED_KEY+'" }.ToFrozenSet(StringComparer.Ordinal)', 1)
    close=registry.rfind("}")
    assert close>0
    registry=registry[:close]+'''
    private static ReviewedBankEntry SyntheticEntry()
    {
        var json=System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String("'''+encoded+'''"));
        var p=MathWorldAPI.Services.WizardProblemContract.Read(json);
        return new ReviewedBankEntry("'''+SKILL+'''",new ReviewedAuthorization(ReviewedBankOmissionPolicy.Digest(p),Omission.Unit));
    }
'''+registry[close:]
    files["Services/ReviewedBankImportRegistry.cs"]=registry
    controller.write_text(patched,encoding="utf-8")
    for path,source in files.items():
        (base/path).write_text(source,encoding="utf-8")
    print("Prepared exact candidate + one CI-only fixed synthetic registration; real registry empty.",flush=True)

def test():
    # Imported only in the actual disposable HTTP test step.
    from integration_problem_history import BASE, api, token_of, wait_ready
    from integration_password_recovery import sql
    from integration_supervisors import login, ADMIN, ADMIN_PWD
    assert os.getenv("GITHUB_ACTIONS")=="true"
    assert BASE==os.getenv("MATHWORLD_TEST_BASE_URL")=="http://127.0.0.1:5061"
    assert sql("SELECT current_database()")=="mathworld_ci"
    wait_ready()
    status, payload=login(ADMIN,ADMIN_PWD)
    assert status==200
    admin=token_of(payload["Data"])
    root="/api/editorial/problems"
    # Synthetic taxonomy IDs exist ONLY in this disposable database.
    sql("""BEGIN;
INSERT INTO "Categories" ("Id","StageId","Order","Icon","NameAr","NameEn","DescriptionAr","DescriptionEn") VALUES
(910001,1,910001,'','اختبار معزول','CI isolated category','','');
INSERT INTO "CurriculumDomains" ("Id","StableKey","NameAr","NameEn","DescriptionAr","DescriptionEn","SortOrder","IsPublished") VALUES
(910001,'ci-reviewed-bank-domain','اختبار','CI isolated domain','','',0,true);
INSERT INTO "CurriculumSkills" ("Id","StableKey","DomainId","StageId","CategoryId","NameAr","NameEn","DescriptionAr","DescriptionEn","SortOrder","IsPublished") VALUES
(910001,'ci-reviewed-bank-synthetic-skill',910001,1,910001,'جمع','CI isolated addition','','',0,true);
INSERT INTO "LearningTracks" ("Id","StageId","Code","Kind","NameAr","NameEn","DescriptionAr","DescriptionEn","SortOrder","Revision","IsPublished") VALUES
(910001,1,'ci-reviewed-bank-synthetic-track','grade','اختبار','CI isolated track','','',0,0,false);
COMMIT;""")
    row={"ContentKey":KEY,"PrimarySkillKey":SKILL,"ProposedTrackCodes":[TRACK],"Content":CONTENT}
    def call(method,path,expected,body=None,token=admin):
        status,payload=api(method,path,body,token)
        assert status==expected,(method,path,status,expected,str(payload)[:300])
        return payload.get("Data",payload)
    def send(items,confirm,status):
        return call("POST",root+"/import",status,{"Items":items,"Confirm":confirm})
    def count():
        return int(sql('SELECT count(*) FROM "CurriculumDraftItems"'))
    def markers():
        return int(sql("""SELECT count(*) FROM "PlatformActivityEvents" WHERE "Action"='ReviewedBankDraftImported'"""))
    before=count()
    before_live=int(sql('SELECT count(*) FROM "Problems"'))
    assert markers()==0
    unknown=copy.deepcopy(row)
    unknown["ContentKey"]="ci-reviewed-bank-unregistered"
    unknown["Content"]["Question"]=pair("سؤال اختبار آخر", "Another CI test question")
    rejected=send([unknown],False,400)
    assert "StructuredSolutionRequired" in rejected["Items"][0]["Errors"]
    retired=copy.deepcopy(row)
    retired["ContentKey"]=RETIRED_KEY
    retired["Content"]["Solution"]["Unit"]=pair("عدد", "count")
    for confirm in (False,True):
        rejected=send([retired],confirm,400)
        assert "ReviewedBankAuthorizationRetired" in rejected["Items"][0]["Errors"]
    assert count()==before and markers()==0
    assert send([row],False,200)["Ready"]==1
    assert count()==before and markers()==0
    send([row,unknown],True,400)
    assert count()==before and markers()==0
    changed=copy.deepcopy(row); changed["Content"]["Points"]=11
    rejected=send([changed],False,400)
    assert "ReviewedBankContentMismatch" in rejected["Items"][0]["Errors"]
    saved=send([row],True,200); assert saved["Created"]==1
    did=saved["DraftIds"][0]
    route=root+"/"+str(did)
    assert count()==before+1 and markers()==1
    original=call("GET",route,200)
    # MVC omits null fields, unlike the stored canonical WizardJson.
    # Require exact stored content, and permit ONLY null omission in the HTTP projection.
    expected_http=copy.deepcopy(CONTENT)
    for option in expected_http["Options"]:
        if option["Reason"] is None:
            del option["Reason"]
    stored=json.loads(sql(f'SELECT "WizardJson" FROM "CurriculumDraftItems" WHERE "Id"={did}'))
    assert stored==CONTENT, "Canonical stored content changed"
    assert original["Status"]=="Draft" and original["Content"]==expected_http, (
        "Unexpected HTTP projection differences",
        sorted(set(original["Content"])^set(expected_http)),
        [k for k in expected_http if original["Content"].get(k)!=expected_http[k]])
    print("PASS: exact stored content and documented null-omitting HTTP projection",flush=True)
    assert send([row],True,200)["Created"]==0 and markers()==1
    send([changed],True,400)
    rejected=call("PUT",route,400,{"Revision":0,"Content":changed["Content"]})
    assert "ReviewedBankContentMismatch" in rejected["Errors"]
    assert call("GET",route,200)["Content"]==original["Content"]
    # Simulate a previously issued key being retired, only in the disposable DB.
    sql(f"""UPDATE "CurriculumDraftItems" SET "ContentKey"='{RETIRED_KEY}' WHERE "Id"={did}""")
    try:
        retired_replay=copy.deepcopy(row)
        retired_replay["ContentKey"]=RETIRED_KEY
        rejected=send([retired_replay],True,400)
        assert "ReviewedBankAuthorizationRetired" in rejected["Items"][0]["Errors"]
        blocked=call("PUT",route,400,{"Revision":0,"Content":retired["Content"]})
        assert "ReviewedBankAuthorizationRetired" in blocked["Errors"]
        blocked=call("POST",route+"/submit",400,{"Revision":0})
        assert "ReviewedBankAuthorizationRetired" in blocked["Errors"]
        assert call("GET",route,200)["Content"]==original["Content"]
    finally:
        sql(f"""UPDATE "CurriculumDraftItems" SET "ContentKey"='{KEY}' WHERE "Id"={did}""")
    marker=int(sql(f"""SELECT "Id" FROM "PlatformActivityEvents" WHERE "Action"='ReviewedBankDraftImported' AND "ResourceId"='{did}'"""))
    def hide_marker():
        sql(f"""UPDATE "PlatformActivityEvents" SET "Action"='ci-marker-held' WHERE "Id"={marker}""")
    def restore_marker():
        sql(f"""UPDATE "PlatformActivityEvents" SET "Action"='ReviewedBankDraftImported' WHERE "Id"={marker}""")
    hide_marker()
    try:
        send([row],True,400)
        blocked=call("POST",route+"/submit",400,{"Revision":0})
        assert "ReviewedBankProvenanceRequired" in blocked["Errors"]
    finally:
        restore_marker()
    pending=call("POST",route+"/submit",200,{"Revision":0})
    assert pending["Status"]=="PendingReview"
    hide_marker()
    try:
        blocked=call("POST",route+"/review",409,{"Revision":1,"Confirm":True,"Note":"Synthetic review"})
        assert "ReviewedBankProvenanceRequired" in blocked["Errors"]
    finally:
        restore_marker()
    approved=call("POST",route+"/review",200,{"Revision":1,"Confirm":True,"Note":"Synthetic review"})
    assert approved["Status"]=="Approved"
    hide_marker()
    try:
        blocked=call("POST",route+"/publish",409,{"Revision":2,"Confirm":True})
        assert "ReviewedBankProvenanceRequired" in blocked["Errors"]
        assert int(sql('SELECT count(*) FROM "Problems"'))==before_live
    finally:
        restore_marker()
    published=call("POST",route+"/publish",200,{"Revision":2,"Confirm":True})
    assert published["Status"]=="Published"
    pid=published["PublishedProblemId"]
    assert int(sql('SELECT count(*) FROM "Problems"'))==before_live+1
    assert sql(f'SELECT count(*) FROM "QuestionOptions" WHERE "ProblemId"={pid}')=="4"
    assert sql(f'SELECT "LatexCode" FROM "QuestionOptions" WHERE "ProblemId"={pid} AND "IsCorrect"')=="5"
    assert sql(f'SELECT count(*) FROM "LearningTrackProblems" WHERE "ProblemId"={pid} AND "TrackId"=910001')=="1"
    assert markers()==1
    call("POST",route+"/publish",409,{"Revision":2,"Confirm":True})
    print("=== REVIEWED BANK SYNTHETIC HTTP REPORT ===",flush=True)
    print(json.dumps({"syntheticRegistered":1,"realApprovedRows":0,
        "unknownStrictRejected":True,"exactPreviewNoWrites":True,"atomicRollback":True,
        "changedDigestRejected":True,"exactReplay":True,"mutatedEditRejected":True,
        "missingMarkerReplaySubmitReviewPublishRejected":True,"retiredStrictPreviewConfirmReplayEditSubmitRejected":True,"syntheticPublished":1,
        "realBankPublished":0,"productionTaxonomyVerified":False}),flush=True)

if __name__=="__main__":
    if len(sys.argv)==4 and sys.argv[1]=="prepare":
        prepare(Path(sys.argv[2]).resolve(),Path(sys.argv[3]).resolve())
    elif sys.argv[1:]==["test"]:
        test()
    else:
        raise SystemExit("CI only: prepare <audit> <base> or test")
