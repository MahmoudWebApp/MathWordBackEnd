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
