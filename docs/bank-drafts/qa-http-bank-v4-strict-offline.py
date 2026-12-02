#!/usr/bin/env python3
"""Real import HTTP boundary for all 254 V4 fixtures, disposable CI only.
Uses one EXISTING CI classification to isolate content validation, not live taxonomy.
Never publishes; the 156 unapproved omission rows must remain blocked.
"""
import copy
import json
import os
import sys
from pathlib import Path
from integration_problem_history import BASE, api, token_of, wait_ready
from integration_password_recovery import sql
from integration_supervisors import login, ADMIN, ADMIN_PWD

ROOT = "/api/editorial/problems/import"
PREFIX = "ci-bank-v4-"
assert BASE == "http://127.0.0.1:5061"
assert os.getenv("MATHWORLD_TEST_BASE_URL") == BASE
assert sql("SELECT current_database()") == "mathworld_ci"
assert len(sys.argv) == 2
fixtures = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))
assert len(fixtures) == len({x["Key"] for x in fixtures}) == 254
assert sum(bool(x["ExpectedOmissions"]) for x in fixtures) == 156
wait_ready()
status, result = login(ADMIN, ADMIN_PWD)
assert status == 200
admin = token_of(result["Data"])
mapping = json.loads(sql("""SELECT json_build_object('stage',s."StageId",'category',s."CategoryId",
    'skill',s."Id",'track',t."Id",'code',t."Code")
    FROM "CurriculumSkills" s JOIN "LearningTracks" t ON t."StageId"=s."StageId"
    WHERE s."StableKey"='ci-wizard-skill' AND s."IsPublished" ORDER BY t."Id" LIMIT 1"""))
before_live = sql('SELECT count(*) FROM "Problems"')
before_drafts = int(sql('SELECT count(*) FROM "CurriculumDraftItems"'))
def snapshot():
    return json.loads(sql("""SELECT coalesce(json_object_agg("ContentKey",json_build_object(
        'id',"Id",'status',"EditorialStatus",'published',"PublishedProblemId",'content',"WizardJson"::jsonb)), '{}'::json)
        FROM "CurriculumDraftItems" WHERE "ContentKey" LIKE 'ci-bank-v4-%'"""))
assert not snapshot(), "requires fresh disposable database"
def send(rows, confirm, token=admin):
    assert 0 < len(rows) <= 50
    body = {"Items": rows, "Confirm": confirm}
    assert len(json.dumps(body,ensure_ascii=False).encode()) < 2_000_000
    status, payload = api("POST", ROOT, body, token)
    return status, payload.get("Data",payload)
def chunks(rows):
    for i in range(0,len(rows),45):
        yield rows[i:i+45]
rows=[]
expected={}
for f in fixtures:
    content=copy.deepcopy(f["Content"])
    # Classification ONLY: no changes to any bilingual question, answer,
    # solution, options, hints or other educational content.
    content.update(StageId=mapping["stage"],CategoryId=mapping["category"],
        PrimarySkillId=mapping["skill"],TrackIds=[mapping["track"]])
    assert not content.get("SecondarySkillIds"), "unexpected secondary skills"
    key=PREFIX+f["Key"]
    assert len(key)<=100
    rows.append({"ContentKey":key,"PrimarySkillKey":"ci-wizard-skill",
        "ProposedTrackCodes":[mapping["code"]],"Content":content})
    expected[key]=bool(f["ExpectedOmissions"])
status,_=send(rows[:1],False,None)
assert status==401
ready=[]
observed={}
unexpected=[]
atomic_rejections=0
for batch in chunks(rows):
    status,payload=send(batch,False)
    assert status in (200,400)
    items=payload["Items"]
    assert len(items)==len(batch)
    by_key={x["ContentKey"]:x for x in items}
    assert set(by_key)=={x["ContentKey"] for x in batch}
    for row in batch:
        key=row["ContentKey"]
        item=by_key[key]
        want=["StructuredSolutionRequired"] if expected[key] else []
        got=item["Errors"]
        observed[key]=item["Status"]
        if sorted(got)!=want or item["Status"]!=("Invalid" if want else "Ready"):
            unexpected.append({"key":key,"expectedErrors":want,"actualErrors":got,"status":item["Status"]})
        if not got and item["Status"]=="Ready":
            ready.append(row)
    if status==400:
        # Even with otherwise valid rows, an invalid item must prevent ALL writes.
        rejected,_=send(batch,True)
        assert rejected==400
        atomic_rejections+=1
    assert not snapshot() and int(sql('SELECT count(*) FROM "CurriculumDraftItems"'))==before_drafts
    assert sql('SELECT count(*) FROM "Problems"')==before_live
print("=== V4 HTTP PREVIEW REPORT ===",flush=True)
print(json.dumps({"rows":len(rows),"ready":len(ready),"blocked":len(rows)-len(ready),
    "expectedBlocked":156,"atomicRejections":atomic_rejections,
    "unexpected":unexpected,"productionTaxonomyVerified":False},ensure_ascii=False),flush=True)
assert not unexpected and len(ready)==98 and len(observed)==254
# Exercise real draft creation and exact replay for the strict-valid subset only.
# No optional-field authorization registry or release approval is created.
for batch in chunks(ready):
    status,preview=send(batch,False)
    assert status==200 and preview["Created"]==0 and preview["Ready"]==len(batch)
    status,created=send(batch,True)
    assert status==200 and created["Created"]==len(batch)
    before=snapshot()
    status,replay=send(batch,True)
    assert status==200 and replay["Created"]==0
    assert all(r["Status"]=="AlreadyExists" for r in replay["Items"])
    assert snapshot()==before
def preserves(actual, expected):
    if isinstance(expected,dict):
        return isinstance(actual,dict) and all(k in actual and preserves(actual[k],v) for k,v in expected.items())
    if isinstance(expected,list):
        return isinstance(actual,list) and len(actual)==len(expected) and all(preserves(a,b) for a,b in zip(actual,expected))
    return actual==expected
saved=snapshot()
assert len(saved)==98
assert set(saved)=={r["ContentKey"] for r in ready}
for row in ready:
    entry=saved[row["ContentKey"]]
    assert entry["status"]=="Draft" and entry["published"] is None
    assert preserves(entry["content"],row["Content"]),row["ContentKey"]
assert int(sql('SELECT count(*) FROM "CurriculumDraftItems"'))==before_drafts+98
assert sql('SELECT count(*) FROM "Problems"')==before_live
print("=== V4 HTTP STRICT REPORT ===",flush=True)
print(json.dumps({"previewRows":254,"strictDraftsCreated":98,"unapprovedBlocked":156,
    "exactReplays":98,"unchangedContentRows":98,"published":0,
    "productionTaxonomyVerified":False,"optionalPolicyIntegrated":False}),flush=True)


# P1-01 student API acceptance: reuse the ten already imported strict drafts.
# This is a disposable CI publication only, NOT an educational approval or live release.
# No document artifacts, no output of content, no real learner data.
import io
import time
import urllib.request
import urllib.error
import zipfile
import xml.etree.ElementTree as ET

P1_KEYS = ["v94-perimeter-square","v94-score-reconstruction","v96-mean-transfer","v99-paired-altitudes","v101-noon-turn","v101-bent-cord","v101-bookends","v102-decimal-slip","v102-count-by-mass","v102-capacity-bound"]
assert os.getenv("GITHUB_ACTIONS")=="true"
assert BASE==os.getenv("MATHWORLD_TEST_BASE_URL")=="http://127.0.0.1:5061"
assert sql("SELECT current_database()")=="mathworld_ci"
assert len(P1_KEYS)==len(set(P1_KEYS))==10
p1={r["ContentKey"]:r["Content"] for r in ready if r["ContentKey"] in {PREFIX+k for k in P1_KEYS}}
assert len(p1)==10
def request_ci(method, path, status, token, body=None, lang="ar", binary=False):
    headers={"Authorization":"Bearer "+token,"X-Language":lang,"Accept-Language":lang}
    data=None
    if body is not None:
        headers["Content-Type"]="application/json"
        data=json.dumps(body).encode()
    for attempt in range(35):
        request=urllib.request.Request(BASE+path,method=method,headers=headers,data=data)
        try:
            with urllib.request.urlopen(request,timeout=60) as response:
                actual,raw,ctype=response.status,response.read(),response.headers.get_content_type()
        except urllib.error.HTTPError as error:
            actual,raw,ctype=error.code,error.read(),error.headers.get_content_type()
        if actual==429 and attempt<34:
            time.sleep(2)
            continue
        assert actual==status,(method,path,status,actual)
        if binary:
            return raw,ctype
        payload=json.loads(raw) if raw else {}
        return payload.get("Data",payload)
    raise AssertionError("bounded CI rate-limit retry exhausted")

for attempt in range(35):
    code,registration=api("POST","/api/auth/register",{
        "FullName":"P1 isolated learner","Email":"p1-student-ci@mathworld.test",
        "Password":"CI_P1_STUDENT_PASSWORD_12345","StageId":mapping["stage"]})
    if code!=429:
        break
    time.sleep(2)
assert code==201
student=token_of(registration["Data"])
uid=int(registration["Data"]["Id"])
sql(f"""UPDATE "Users" SET "SubscriptionType"='Premium',"PremiumExpiresAtUtc"=NULL WHERE "Id"={uid}""")
root="/api/editorial/problems"
passed=[]
pdf_count=word_count=0
for key in P1_KEYS:
    full=PREFIX+key
    content=p1[full]
    did=int(saved[full]["id"])
    path=f"{root}/{did}"
    pending=request_ci("POST",path+"/submit",200,admin,{"Revision":0})
    assert pending["Status"]=="PendingReview"
    approved=request_ci("POST",path+"/review",200,admin,{"Revision":pending["Revision"],"Confirm":True,
        "Note":"CI-only technical exercise; not a human math approval"})
    assert approved["Status"]=="Approved"
    published=request_ci("POST",path+"/publish",200,admin,{"Revision":approved["Revision"],"Confirm":True})
    assert published["Status"]=="Published"
    pid=int(published["PublishedProblemId"])
    problem=f"/api/problems/{pid}"
    def hidden(d):
        assert all(d.get(k) is None for k in ("CorrectOptionId","DetailedSolution","SolutionStructure","YoutubeSolutionUrl")),key
        assert all(o.get("IsCorrect") is None for o in d.get("Options",[])),key
    for lang in ("ar","en"):
        label="Ar" if lang=="ar" else "En"
        detail=request_ci("GET",problem,200,student,lang=lang)
        hidden(detail)
        assert detail["QuestionText"]==content["Question"][label],key
        assert detail["Title"]==content["Title"][label],key
        assert [o["LatexCode"] for o in detail["Options"]]==[o["LatexCode"] for o in content["Options"]],key
        h=request_ci("GET",problem+"/hints",200,student,lang=lang)
        assert h["RevealedCount"]==0 and h["Hints"]==[],key
        request_ci("GET",problem+"/export-content?language="+lang,403,student,lang=lang)
    request_ci("POST",problem+"/hints",409,student,{"Level":2})
    for level in (1,2):
        request_ci("POST",problem+"/hints",200,student,{"Level":level})
        for lang in ("ar","en"):
            label="Ar" if lang=="ar" else "En"
            h=request_ci("GET",problem+"/hints",200,student,lang=lang)
            assert h["RevealedCount"]==level,key
            assert [x["Text"] for x in h["Hints"]]==[x[label] for x in content["Hints"][:level]],key
    opts=detail["Options"]
    correct=next(o["Id"] for i,o in enumerate(opts) if content["Options"][i]["IsCorrect"])
    wrong=next(o["Id"] for i,o in enumerate(opts) if not content["Options"][i]["IsCorrect"])
    def answer(oid):
        return {"ProblemId":pid,"SelectedOptionId":oid,"TimeSpentSeconds":5}
    bad=request_ci("POST","/api/problems/submit",200,student,answer(wrong))
    assert not bad["IsCorrect"] and bad["UsedHint"] and bad["CanRetry"],key
    hidden(bad)
    request_ci("GET",problem+"/export-content?language=ar",403,student)
    good=request_ci("POST","/api/problems/submit",200,student,answer(correct))
    assert good["IsCorrect"] and good["CorrectOptionId"]==correct and good["UsedHint"],key
    for lang in ("ar","en"):
        label="Ar" if lang=="ar" else "En"
        after=request_ci("GET",problem,200,student,lang=lang)
        assert after["CorrectOptionId"]==correct and after["SolutionStructure"]["FormulaLatex"]==content["Solution"]["FormulaLatex"],key
        assert after["SolutionStructure"]["Result"]==content["Solution"]["Result"][label],key
        assert after["DetailedSolution"],key
        exp=request_ci("GET",problem+"/export-content?language="+lang,200,student,lang=lang)
        assert exp["Language"]==lang and exp["Title"]==content["Title"][label] and exp["Question"]==content["Question"][label],key
        assert exp["Solution"]==after["DetailedSolution"],key
        assert [o["LatexCode"] for o in exp["Options"]]==[o["LatexCode"] for o in content["Options"]],key
        assert [o["IsCorrect"] for o in exp["Options"]]==[o["IsCorrect"] for o in content["Options"]],key
        for fmt in ("pdf","docx"):
            raw,ctype=request_ci("GET",problem+"/export?language="+lang+"&format="+fmt,200,student,lang=lang,binary=True)
            assert len(raw)>1000,key
            if fmt=="pdf":
                assert ctype=="application/pdf" and raw.startswith(b"%PDF-"),key
                pdf_count+=1
            else:
                assert ctype=="application/vnd.openxmlformats-officedocument.wordprocessingml.document",key
                with zipfile.ZipFile(io.BytesIO(raw)) as z:
                    xml=ET.fromstring(z.read("word/document.xml"))
                    ns="{http://schemas.openxmlformats.org/wordprocessingml/2006/main}"
                    assert xml.tag==ns+"document" and bool(list(xml.iter(ns+"bidi")))==(lang=="ar"),key
                word_count+=1
    passed.append(key)
assert len(passed)==10 and pdf_count==20 and word_count==20
assert int(sql('SELECT count(*) FROM "Problems"'))==int(before_live)+10
print("=== P1-01 DISPOSABLE STUDENT HTTP ACCEPTANCE ===",flush=True)
print(json.dumps({"keys":passed,"studentApiAccepted":10,"pdf":pdf_count,"docx":word_count,
    "ciOnlyPublished":10,"humanApproval":0,"visualInspectionCompleted":False,
    "fullWebFlutterAccepted":False,"productionPublished":0,"productionTaxonomyVerified":False}),flush=True)
