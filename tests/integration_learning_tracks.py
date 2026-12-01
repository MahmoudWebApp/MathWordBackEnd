"""Track mapping integration, invoked inside the existing disposable journey suite."""
import os, subprocess, io, zipfile, urllib.request, urllib.error, json
from pathlib import Path
from statistics import median
from time import perf_counter
from integration_learning_journey import expect, BASE
def sql(q):
    assert BASE.startswith(("http://127.0.0.1:","http://localhost:"))
    return subprocess.check_output(["psql","-X","-h","127.0.0.1","-U","postgres","-d","mathworld_ci","-v","ON_ERROR_STOP=1","-Atc",q],env={**os.environ,"PGPASSWORD":"ci_only_password"},text=True).strip()
def fixture_sql(q):
    # Large bilingual fixture data exceeds the OS limit for a single argv entry.
    # Always use the same disposable local DB as sql(), never a deployment URL.
    assert BASE.startswith(("http://127.0.0.1:","http://localhost:"))
    subprocess.run(["psql","-X","-h","127.0.0.1","-U","postgres","-d","mathworld_ci","-v","ON_ERROR_STOP=1"],
        input=q,text=True,check=True,env={**os.environ,"PGPASSWORD":"ci_only_password"},stdout=subprocess.DEVNULL)

def measure_read(label, route, token, validate, samples=7):
    """Record HTTP latency, not database-only timing; disposable local API."""
    assert BASE.startswith(("http://127.0.0.1:", "http://localhost:"))
    durations=[]
    for _ in range(samples):
        started=perf_counter()
        data=expect("GET",route,200,token=token)
        durations.append(round((perf_counter()-started)*1000,2))
        validate(data)
    print("PERF_READ "+json.dumps({
        "label":label,"scope":"disposable_ci_fixture",
        "samples_ms":durations,"first_ms":durations[0],
        "median_ms":round(median(durations),2),"max_ms":max(durations)
    }),flush=True)

def literal(value):
    return "'" + value.replace("'", "''") + "'"

def verify_reviewed_batch(admin, student, all_tracks):
    # The migration-only database has no published production bank. Build exact
    # source-match fixtures from the embedded package, then remove only those
    # fixture rows. This tests the real endpoint, not a test-only API override.
    manifest=json.loads((Path(__file__).resolve().parents[1]/"content/editorial/g1-track-draft-batch-20261124.json").read_text(encoding="utf-8"))
    groups=manifest["Tracks"]
    rows=[(group["StageId"],row) for group in groups for row in group["Rows"]]
    ids=",".join(str(row["ProblemId"]) for _,row in rows)
    skills={row["PrimarySkillId"]:(stage,row["CategoryId"],row["StableKey"]) for stage,row in rows}
    skill_ids=",".join(map(str,skills))
    categories={row["CategoryId"]:stage for stage,row in rows}
    cat_ids=",".join(map(str,categories))
    expected_count=len(rows)
    # Seed legacy catalog identities in the disposable DB only. Production
    # creation is locked; exercise that boundary explicitly.
    new_tracks=[]
    for code in ('numerical-analysis','mathematical-optimization'):
        expect('POST','/api/admin/learning-tracks',409,{'StageId':4,'Code':code,'Kind':'course','NameAr':'مساق تجريبي','NameEn':code,'SortOrder':99},admin)
        tid=int(sql(f"""INSERT INTO "LearningTracks" ("StageId","Code","Kind","NameAr","NameEn","DescriptionAr","DescriptionEn","SortOrder","IsPublished","Revision") VALUES (4,{literal(code)},'course','مساق تجريبي',{literal(code)},'','',99,false,0) RETURNING "Id" """).splitlines()[0])
        new_tracks.append(next(x for x in expect('GET','/api/admin/learning-tracks',200,token=admin)["Items"] if x["Track"]["Id"]==tid))
    all_tracks=all_tracks+new_tracks
    assert expected_count+manifest["ExcludedCount"]==773 and len(groups)==19
    assert len({row["ProblemId"] for _,row in rows})==expected_count
    assert sql(f'SELECT COUNT(*) FROM "Problems" WHERE "Id" IN ({ids})')=="0"
    assert sql(f'SELECT COUNT(*) FROM "CurriculumSkills" WHERE "Id" IN ({skill_ids})')=="0"
    assert all(x["Track"]["Revision"]==0 and not x["Track"]["IsPublished"] for x in all_tracks)
    existing={int(x) for x in sql(f'SELECT "Id" FROM "Categories" WHERE "Id" IN ({cat_ids})').splitlines()}
    added=[(cid,stage) for cid,stage in categories.items() if cid not in existing]
    assert sql('SELECT COUNT(*) FROM "LearningTrackProblems"')=="0"
    domain=int(sql("""INSERT INTO "CurriculumDomains" ("StableKey","NameAr","NameEn","IsPublished") VALUES ('ci-reviewed-batch','اختبار','CI fixture',true) RETURNING "Id" """).splitlines()[0])
    statements=["BEGIN;","SET LOCAL standard_conforming_strings=on;"]
    for cid,stage in added:
        statements.append(f'''INSERT INTO "Categories" ("Id","NameAr","NameEn","Icon","Order","StageId","DescriptionAr","DescriptionEn") VALUES ({cid},'اختبار','CI fixture','test',100,{stage},'','');''')
    for sid,(stage,cid,key) in skills.items():
        statements.append(f'''INSERT INTO "CurriculumSkills" ("Id","StableKey","DomainId","StageId","CategoryId","NameAr","NameEn","IsPublished") VALUES ({sid},{literal(key)},{domain},{stage},{cid},'اختبار','CI fixture',true);''')
    for stage,row in rows:
        pid,cid,sid=row["ProblemId"],row["CategoryId"],row["PrimarySkillId"]
        ar,en=literal(row["ExpectedQuestionAr"]),literal(row["ExpectedQuestionEn"])
        statements.append(f'''INSERT INTO "Problems" ("Id","TitleAr","TitleEn","QuestionTextAr","QuestionTextEn","DetailedSolutionAr","DetailedSolutionEn","StageId","CategoryId","Points","ViewsCount","SolvedCount","CreatedAt") VALUES ({pid},'اختبار','CI fixture',{ar},{en},'اختبار','CI fixture',{stage},{cid},10,0,0,now());''')
        statements.append(f'''INSERT INTO "CurriculumProblemSkills" ("ProblemId","SkillId","IsPrimary") VALUES ({pid},{sid},true);''')
    statements.append("COMMIT;")
    fixture_sql("\n".join(statements))
    root="/api/admin/learning-tracks/reviewed-draft-batch"
    def link_count():
        return int(sql('SELECT COUNT(*) FROM "LearningTrackProblems"'))
    try:
        preview=expect("POST",root,200,{"Confirm":False},admin)
        assert not preview["Confirmed"] and preview["AppliedTracks"]==0
        assert len(preview["Items"])==19 and sum(x["Problems"] for x in preview["Items"])==expected_count
        assert all(x["Status"]=="Ready" for x in preview["Items"])
        assert link_count()==0
        revisions=[{"Id":x["Id"],"Revision":x["Revision"]} for x in preview["Items"]]
        confirm={"Confirm":True,"Revisions":revisions}
        expect("POST",root,403,confirm,student)
        expect("POST",root,400,{"Confirm":True,"Revisions":[None]+revisions[1:]},admin)
        expect("POST",root,400,{"Confirm":True,"Revisions":[dict(revisions[0],Revision=-1)]+revisions[1:]},admin)
        stale=[dict(x) for x in revisions]
        stale[0]["Revision"]+=1
        expect("POST",root,409,{"Confirm":True,"Revisions":stale},admin)
        assert link_count()==0
        # A source changed after preview must abort the whole confirmation.
        row=rows[0][1]
        pid=row["ProblemId"]
        sql(f'''UPDATE "Problems" SET "QuestionTextEn"='changed after preview' WHERE "Id"={pid}''')
        expect("POST",root,409,confirm,admin)
        assert link_count()==0
        sql(f'''UPDATE "Problems" SET "QuestionTextEn"={literal(row["ExpectedQuestionEn"])} WHERE "Id"={pid}''')
        saved=expect("POST",root,200,confirm,admin)
        assert saved["Confirmed"] and saved["AppliedTracks"]==19
        assert link_count()==expected_count
        assert int(sql('SELECT COUNT(*) FROM "LearningTrackCategories"'))==sum(len({r["CategoryId"] for r in g["Rows"]}) for g in groups)
        assert int(sql('SELECT COUNT(*) FROM "LearningTrackSkills"'))==sum(len({r["PrimarySkillId"] for r in g["Rows"]}) for g in groups)
        assert sql('SELECT COUNT(*) FROM "LearningTracks" WHERE "IsPublished"')=="0"
        assert sql('SELECT COUNT(*) FROM "LearningTracks" WHERE "Revision"=1')=="19"
        expect("POST",root,409,confirm,admin)
        repeat=expect("POST",root,200,{"Confirm":False},admin)
        assert all(x["Status"]=="AlreadyMapped" for x in repeat["Items"])
        again=expect("POST",root,200,{"Confirm":True,"Revisions":[{"Id":x["Id"],"Revision":x["Revision"]} for x in repeat["Items"]]},admin)
        assert again["AppliedTracks"]==0 and link_count()==expected_count
        assert sql('SELECT COUNT(*) FROM "LearningTracks" WHERE "Revision"=1')=="19"
        print(f"PASS: reviewed {expected_count}-question batch preview, stale/source rejection, atomic mapping and idempotence; no publication")
    finally:
        track_ids=",".join(str(x["Track"]["Id"]) for x in all_tracks)
        fixture_sql(f'''BEGIN;
DELETE FROM "LearningTrackProblems" WHERE "TrackId" IN ({track_ids});
DELETE FROM "LearningTrackSkills" WHERE "TrackId" IN ({track_ids});
DELETE FROM "LearningTrackCategories" WHERE "TrackId" IN ({track_ids});
UPDATE "LearningTracks" SET "Revision"=0 WHERE "Id" IN ({track_ids}) AND NOT "IsPublished";
DELETE FROM "PlatformActivityEvents" WHERE "Action"='LearningTrackReviewedDraftMapped' AND "Resource"='LearningTrack';
DELETE FROM "Problems" WHERE "Id" IN ({ids});
DELETE FROM "CurriculumSkills" WHERE "Id" IN ({skill_ids});
DELETE FROM "CurriculumDomains" WHERE "Id"={domain};
DELETE FROM "LearningTracks" WHERE "Id" IN ({",".join(str(x["Track"]["Id"]) for x in new_tracks)});
''' + (f'DELETE FROM "Categories" WHERE "Id" IN ({",".join(str(cid) for cid,_ in added)});\n' if added else "") + "COMMIT;")

def verify_tracks(admin, student, uid, stage1, stage2):
    root="/api/admin/learning-tracks"
    all_tracks=expect("GET",root,200,token=admin)["Items"]
    assert len(all_tracks)==17 and all(not x["Track"]["IsPublished"] for x in all_tracks)
    assert expect("GET",f"/api/stages/{stage1}/tracks",200)["Items"]==[]
    assert expect("GET","/api/users/learning-track",200,token=student).get("TrackId") is None
    expect("GET",root,403,token=student)
    expect("POST","/api/admin/stages",409,{"NameAr":"اختبار","NameEn":"Test","Order":99},admin)
    expect("DELETE",f"/api/admin/stages/{stage1}",409,token=admin)
    assert sql(f'SELECT COUNT(*) FROM "EducationalStages" WHERE "Id"={stage1}')=="1"
    expect("POST",root+"/reviewed-draft-batch",403,{"Confirm":False},student)
    expect("POST",root+"/reviewed-draft-batch",400,{"Confirm":True},admin)
    # The production manifest is not valid against this disposable fixture.
    expect("POST",root+"/reviewed-draft-batch",409,{"Confirm":False},admin)
    assert sql('SELECT COUNT(*) FROM "LearningTrackProblems"')=="0"
    verify_reviewed_batch(admin, student, all_tracks)
    t=next(x["Track"] for x in all_tracks if x["Track"]["StageId"]==stage1)
    tid=t["Id"]
    expect("PUT",f"{root}/{tid}/publication",409,{"Revision":0,"Publish":True},admin)
    expect("GET",f"/api/learning-tracks/{tid}",404)
    expect("PUT","/api/users/learning-track",404,{"TrackId":tid},student)
    # Test-only explicit content linkage, never a production inference.
    category=expect("GET",f"/api/stages/{stage1}/free-categories",200)["FreeCategoryIds"][0]
    problem=expect("POST","/api/admin/problems",201,{
        "TitleAr":"اختبار الصف","TitleEn":"Grade fixture","QuestionTextAr":"ما نتيجة $1+1$؟",
        "QuestionTextEn":"What is $1+1$?","DetailedSolutionAr":"الجمع: $1+1=2$\n$\\frac{4}{2}=2$",
        "DetailedSolutionEn":"Addition: $1+1=2$\n$\\frac{4}{2}=2$","StageId":stage1,"CategoryId":category,"Points":10,
        "Options":[{"LatexCode":str(i),"IsCorrect":i==2,"Order":i} for i in range(1,5)]},admin)
    pid=problem["Id"]
    domain=int(sql("""INSERT INTO "CurriculumDomains" ("StableKey","NameAr","NameEn","DescriptionAr","DescriptionEn","SortOrder","IsPublished") VALUES ('ci-track-domain','اختبار','Test','','',0,true) RETURNING "Id" """).splitlines()[0])
    skill=int(sql(f"""INSERT INTO "CurriculumSkills" ("StableKey","DomainId","StageId","CategoryId","NameAr","NameEn","DescriptionAr","DescriptionEn","SortOrder","IsPublished") VALUES ('ci-track-skill',{domain},{stage1},{category},'جمع','Addition','','',0,true) RETURNING "Id" """).splitlines()[0])
    sql(f'INSERT INTO "CurriculumProblemSkills" ("ProblemId","SkillId","IsPrimary") VALUES ({pid},{skill},true)')
    wrong=int(sql(f'SELECT "Id" FROM "Categories" WHERE "StageId"={stage2} LIMIT 1'))
    expect("PUT",f"{root}/{tid}/mapping",400,{"Revision":0,"CategoryIds":[wrong],"SkillIds":[skill],"ProblemIds":[pid]},admin)
    mapped=expect("PUT",f"{root}/{tid}/mapping",200,{"Revision":0,"CategoryIds":[category],"SkillIds":[skill],"ProblemIds":[pid]},admin)
    assert mapped["Revision"]==1
    expect("PUT",f"{root}/{tid}/metadata",409,{"Revision":0,"NameAr":"اختبار","NameEn":"Test"},admin)
    expect("PUT",f"{root}/{tid}/metadata",200,{"Revision":1,"NameAr":"الصف التجريبي","NameEn":"Grade fixture","SortOrder":1},admin)
    expect("PUT",f"{root}/{tid}/publication",200,{"Revision":2,"Publish":True},admin)
    assert len(expect("GET",f"/api/stages/{stage1}/tracks",200)["Items"])==1
    detail=expect("GET",f"/api/learning-tracks/{tid}",200)
    assert detail["Categories"][0]["IsFree"] and detail["Categories"][0]["ProblemsCount"]==1
    # Real multipart scoped creation; empty category must not change the live
    # track catalogue or Free access, and stale revision must not create a row.
    def create_scoped(revision, stage, token):
        fields={"NameAr":"فئة اختبار الربط","NameEn":"CI scoped category","StageId":stage,"TrackId":tid,"TrackRevision":revision,"Order":10000}
        boundary="MathWorldScopedCategoryTest"
        body="".join(f'--{boundary}\r\nContent-Disposition: form-data; name="{key}"\r\n\r\n{value}\r\n' for key,value in fields.items())+f'--{boundary}--\r\n'
        req=urllib.request.Request(BASE+"/api/admin/categories",data=body.encode(),headers={"Authorization":"Bearer "+token,"Content-Type":"multipart/form-data; boundary="+boundary},method="POST")
        try:
            with urllib.request.urlopen(req,timeout=20) as response:
                return response.status,json.loads(response.read())
        except urllib.error.HTTPError as error:
            raw=error.read()
            return error.code,json.loads(raw) if raw else {}
    assert create_scoped(3,stage1,student)[0]==403
    assert create_scoped(2,stage1,admin)[0]==409
    assert create_scoped(3,stage2,admin)[0]==409
    assert sql('SELECT COUNT(*) FROM "Categories" WHERE "NameEn"=\'CI scoped category\'')=="0"
    status,created=create_scoped(3,stage1,admin)
    assert status==201,created
    new_category=created["Data"]["Id"]
    scoped=expect("GET",f"{root}/{tid}",200,token=admin)
    assert scoped["Track"]["Revision"]==4 and new_category in scoped["CategoryIds"]
    public=expect("GET",f"/api/learning-tracks/{tid}",200)
    assert public["Categories"]==detail["Categories"]
    assert create_scoped(3,stage1,admin)[0]==409
    assert sql('SELECT COUNT(*) FROM "Categories" WHERE "NameEn"=\'CI scoped category\'')=="1"
    # Remove only the disposable fixture after checking publication behavior.
    sql(f'DELETE FROM "Categories" WHERE "Id"={new_category}')
    print("PASS: atomic category creation in a published grade, stale and cross-stage rejection, hidden empty category")

    assert all(set(x)<={"Id","CategoryId","TitleAr","TitleEn"} for x in detail["Examples"])
    expect("PUT","/api/users/learning-track",200,{"TrackId":tid},student)
    assert expect("GET","/api/users/learning-track",200,token=student)["TrackId"]==tid
    assert expect("GET",f"/api/users/learning-tracks/{tid}/progress",200,token=student)["Solved"]==0
    # New learner: empty notebook and archive remain real successful responses.
    for mode in ("includeArchived=false","includeArchived=true","includeAllUnsolved=true"):
        for due_only in ("false","true"):
            route=f"/api/users/error-notebook?{mode}&page=1&pageSize=5&stageId={stage1}&dueOnly={due_only}"
            assert expect("GET",route,200,token=student)==[]
            req=urllib.request.Request(BASE+route,headers={"Authorization":"Bearer "+student})
            with urllib.request.urlopen(req,timeout=20) as response:
                assert response.headers.get("X-Total-Count")=="0"
                assert response.headers.get("X-Due-Count")=="0"
    journey=expect("GET",f"/api/users/journey?stageId={stage1}",200,token=student)
    assert journey["TrackId"]==tid and journey["TotalProblems"]==1 and journey["TrackPracticeIsolationEnabled"]
    scoped=expect("GET",f"/api/problems/search?stageId={stage1}",200,token=student)
    assert scoped["Total"]==1 and scoped["Results"][0]["Id"]==pid
    search_route=f"/api/problems/search?stageId={stage1}&categoryId={category}&pageSize=5"
    # Repeated reads reveal first-query overhead without weakening correctness.
    for _ in range(3):
        search=expect("GET",search_route,200,token=student)
        assert search["Total"]==1 and search["PageSize"]==5
        assert search["Results"][0]["Id"]==pid
        assert not search["Results"][0]["IsSolved"] and not search["Results"][0]["HasAttempted"]
    anonymous=expect("GET",search_route,200)
    assert any(x["Id"]==pid for x in anonymous["Results"]) or anonymous["Total"]>5
    assert all(not x["IsSolved"] and not x["HasAttempted"] for x in anonymous["Results"])
    empty_search=expect("GET",search_route+"&q=__absent_mathworld_fixture__",200,token=student)
    assert empty_search["Total"]==0 and empty_search["Results"]==[]
    expect("GET",search_route+"&hideSolved=true",401)
    outside=sql(f'SELECT "Id" FROM "Problems" WHERE "StageId"={stage1} AND "CategoryId"={category} AND "Id"<>{pid} LIMIT 1')
    if outside:
        expect("GET",f"/api/problems/{outside}",403,token=student)
        expect("POST","/api/problems/submit",403,{"ProblemId":int(outside),"SelectedOptionId":1,"TimeSpentSeconds":1},student)
        expect("GET",f"/api/problems/{outside}/diagram",403,token=student)
    expect("POST","/api/users/practice/reset",409,{"StageId":stage1},student)
    before_reset_version=expect("GET",f"/api/problems/{pid}",200,token=student)["PracticeCycleVersion"]
    for reset_scope in ({"StageId":stage1,"TrackId":tid},{"StageId":stage1,"TrackId":tid,"CategoryId":category}):
        rejected=expect("POST","/api/users/practice/reset",409,reset_scope,student)
        assert rejected["Message"]=="PracticeScopeIncomplete"
    assert expect("GET",f"/api/problems/{pid}",200,token=student)["PracticeCycleVersion"]==before_reset_version
    expect("GET","/api/users/learning-tracks/continue",403,token=student)
    # Disposable fixture only: verify Premium's scoped resume, challenge and
    # report do not return unrelated problems in the same stage.
    sql(f"""UPDATE "Users" SET "SubscriptionType"='Premium',"PremiumExpiresAtUtc"=NULL WHERE "Id"={uid}""")
    export_route=f"/api/problems/{pid}/export-content"
    expect("GET",export_route+"?language=en",401)
    expect("GET",export_route+"?language=fr",400,token=student)
    expect("GET",export_route+"?language=en",403,token=student)
    resume=expect("GET","/api/users/learning-tracks/continue",200,token=student)
    assert resume["TrackId"]==tid and resume["Problem"]["Id"]==pid
    expect("GET",f"/api/problems/{pid}/hints?practiceScopeId=0",409,token=student)
    expect("POST",f"/api/problems/{pid}/hints",409,{"Level":1,"PracticeScopeId":0},student)
    expect("GET",f"/api/problems/{pid}/hints?practiceScopeId={tid}",200,token=student)
    expect("GET",f"/api/problems/{pid}/hints?practiceScopeId={tid}",401)
    if outside:
        expect("GET",f"/api/problems/{outside}/hints?practiceScopeId={tid}",403,token=student)
    challenge=expect("GET","/api/users/daily-challenge",200,token=student)
    assert challenge["TrackId"]==tid and [p["Id"] for p in challenge["Problems"]]==[pid]
    report=expect("GET",f"/api/users/premium-report?stageId={stage1}",200,token=student)
    assert report["TrackId"]==tid and report["TotalProblems"]==1
    historical=expect("GET",f"/api/users/journey?stageId={stage2}",200,token=student)
    assert historical.get("TrackId") is None and historical["StageId"]==stage2
    sql(f"""UPDATE "Users" SET "SubscriptionType"='Free' WHERE "Id"={uid}""")
    expect("GET",f"/api/problems/{pid}/hints?practiceScopeId={tid}",403,token=student)
    practice=f"/api/users/learning-tracks/{tid}/categories/{category}/problems"
    catalog=expect("GET",practice,200,token=student)
    assert catalog["Items"][0]["Id"]==pid and catalog["PageSize"]==5
    assert not any(catalog["Items"][0][k] for k in ("IsSolved","HasAttempted","IsFavorite"))
    beyond=expect("GET",practice+"?page=2&pageSize=5",200,token=student)
    assert beyond["Total"]==1 and beyond["Page"]==2 and beyond["PageSize"]==5 and beyond["Items"]==[]
    from urllib.parse import quote
    for title in (catalog["Items"][0]["TitleAr"],catalog["Items"][0]["TitleEn"]):
        found=expect("GET",practice+"?q="+quote(title[:100]),200,token=student)
        assert found["Total"]==1 and found["Items"][0]["Id"]==pid
    empty=expect("GET",practice+"?q=__absent_mathworld_fixture__",200,token=student)
    assert empty["Total"]==0 and empty["Items"]==[]
    expect("GET",practice+"?q="+("a"*121),400,token=student)
    next_route=f"/api/users/learning-tracks/{tid}/categories/{category}/next?afterProblemId={pid}"
    empty_next=expect("GET",next_route,200,token=student)
    assert empty_next["HasNext"] is False and empty_next.get("Problem") is None
    expect("GET",next_route,401)
    expect("GET",f"/api/users/learning-tracks/{tid}/categories/{category}/next?afterProblemId=0",400,token=student)
    detail=expect("GET",f"/api/problems/{pid}",200,token=admin)
    option=next(x["Id"] for x in detail["Options"] if x["IsCorrect"])
    assert expect("GET",f"/api/problems/{pid}",200,token=student)["PracticeScopeId"]==tid
    expect("POST","/api/problems/submit",409,{"ProblemId":pid,"SelectedOptionId":option,"TimeSpentSeconds":4},student)
    expect("POST","/api/problems/submit",200,{"ProblemId":pid,"SelectedOptionId":option,"TimeSpentSeconds":4,"PracticeScopeId":tid},student)
    assert expect("GET",practice,200,token=student)["Items"][0]["IsSolved"]
    expect("GET",export_route+"?language=en",403,token=student)
    filtered=expect("GET",practice+"?hideSolved=true",200,token=student)
    assert filtered["Total"]==0 and filtered["Items"]==[]
    assert expect("GET",practice+"?hideSolved=false",200,token=student)["Total"]==1
    solved_search=expect("GET",search_route,200,token=student)
    assert solved_search["Results"][0]["IsSolved"] and solved_search["Results"][0]["HasAttempted"]
    hidden_search=expect("GET",search_route+"&hideSolved=true",200,token=student)
    assert hidden_search["Total"]==0 and hidden_search["Results"]==[]
    assert expect("GET",f"/api/users/learning-tracks/{tid}/progress",200,token=student)["Solved"]==1
    assert expect("GET",f"/api/users/journey?stageId={stage1}",200,token=student)["SolvedProblems"]==1
    assert expect("GET","/api/users/dashboard",200,token=student)["SolvedProblemsCount"]==1
    def list_page(kind,page,total,expected_ids):
        request=urllib.request.Request(BASE+f"/api/users/{kind}?page={page}&pageSize=5",headers={"Authorization":"Bearer "+student})
        with urllib.request.urlopen(request,timeout=30) as response:
            assert int(response.headers["X-Total-Count"])==total
            rows=json.load(response)["Data"]
        assert [row["Id"] for row in rows]==expected_ids
        return rows
    assert list_page("solved",1,1,[pid])[0]["IsSolved"]
    list_page("solved",2,1,[])
    list_page("favorites",1,0,[])

    other=next(x["Track"] for x in all_tracks if x["Track"]["StageId"]==stage1 and x["Track"]["Id"]!=tid)
    oid=other["Id"]
    expect("PUT",f"{root}/{oid}/mapping",200,{"Revision":0,"CategoryIds":[category],"SkillIds":[skill],"ProblemIds":[pid]},admin)
    expect("PUT",f"{root}/{oid}/publication",200,{"Revision":1,"Publish":True},admin)
    public_tracks=expect("GET",f"/api/stages/{stage1}/tracks",200)["Items"]
    assert {x["Id"] for x in public_tracks}=={tid,oid}
    assert all(x["ProblemsCount"]==x["CategoriesCount"]==x["SkillsCount"]==x["FreeProblemsCount"]==1 for x in public_tracks)
    expect("PUT","/api/users/learning-track",200,{"TrackId":oid},student)
    expect("GET",practice,403,token=student)
    expect("GET",next_route,403,token=student)
    assert expect("GET",f"/api/users/learning-tracks/{oid}/progress",200,token=student)["Solved"]==0
    other_search=expect("GET",search_route+"&hideSolved=true",200,token=student)
    assert other_search["Total"]==1 and other_search["Results"][0]["Id"]==pid
    assert not other_search["Results"][0]["IsSolved"]
    expect("POST","/api/users/favorite/toggle",200,{"ProblemId":pid,"IsFavorite":True},student)
    wrong_option=next(x["Id"] for x in detail["Options"] if not x["IsCorrect"])
    assert expect("GET",f"/api/problems/{pid}",200,token=student)["PracticeScopeId"]==oid
    expect("POST","/api/problems/submit",409,{"ProblemId":pid,"SelectedOptionId":wrong_option,"TimeSpentSeconds":3,"PracticeScopeId":tid},student)
    expect("POST","/api/problems/submit",409,{"ProblemId":pid,"SelectedOptionId":wrong_option,"TimeSpentSeconds":3,"PracticeScopeId":0},student)
    wrong=expect("POST","/api/problems/submit",200,{"ProblemId":pid,"SelectedOptionId":wrong_option,"TimeSpentSeconds":3,"PracticeScopeId":oid},student)
    assert not wrong["IsCorrect"]
    other_catalog=expect("GET",f"/api/users/learning-tracks/{oid}/categories/{category}/problems",200,token=student)
    assert other_catalog["Total"]==1 and len(other_catalog["Items"])==1
    other_item=other_catalog["Items"][0]
    assert other_item["Id"]==pid and not other_item["IsSolved"] and other_item["HasAttempted"] and other_item["IsFavorite"]
    assert expect("GET",f"/api/users/journey?stageId={stage1}",200,token=student)["SolvedProblems"]==0
    assert len(expect("GET","/api/users/error-notebook",200,token=student))==1
    def notebook_page(page, stage, total, expected_ids):
        route=f"/api/users/error-notebook?includeAllUnsolved=true&page={page}&pageSize=5&stageId={stage}"
        request=urllib.request.Request(BASE+route,headers={"Authorization":"Bearer "+student})
        with urllib.request.urlopen(request,timeout=30) as response:
            assert int(response.headers["X-Total-Count"])==total
            assert 0<=int(response.headers["X-Due-Count"])<=total
            rows=json.load(response)["Data"]
        assert [row["Id"] for row in rows]==expected_ids
        assert all(row["NotebookTrackId"]==oid for row in rows)
    notebook_page(1,stage1,1,[pid])
    notebook_page(2,stage1,1,[])
    notebook_page(1,stage2,0,[])
    list_page("solved",1,0,[])
    current_favorite=list_page("favorites",1,1,[pid])[0]
    assert not current_favorite["IsSolved"] and current_favorite["HasAttempted"]
    list_page("favorites",2,1,[])
    sql(f"""UPDATE "Users" SET "SubscriptionType"='Premium',"PremiumExpiresAtUtc"=NULL WHERE "Id"={uid}""")
    expect("GET",export_route+"?language=en",403,token=student)
    # The same shared question has different practice histories per grade.
    expect("GET",f"/api/users/premium-analytics?trackId={tid}",400,token=student)
    notebook_page(1,stage1,1,[pid])
    notebook_page(2,stage1,1,[])
    new_report=expect("GET",f"/api/users/premium-analytics?trackId={oid}",200,token=student)
    new_badges=expect("GET","/api/users/achievements",200,token=student)["Badges"]
    assert not next(b for b in new_badges if b["Key"]==f"track_{oid}_grade_champion")["Earned"]
    assert not any(b["Key"]==f"track_{tid}_grade_champion" for b in new_badges)
    expect("PUT","/api/users/learning-track",200,{"TrackId":tid},student)
    assert list_page("favorites",1,1,[pid])[0]["IsSolved"]
    restored_item=expect("GET",practice,200,token=student)["Items"][0]
    assert restored_item["IsSolved"] and restored_item["HasAttempted"] and restored_item["IsFavorite"]
    assert list_page("solved",1,1,[pid])[0]["HasAttempted"]
    for language in ("ar","en"):
        exported=expect("GET",export_route+"?language="+language,200,token=student)
        assert exported["Language"]==language and exported["Question"] and exported["Solution"]
        assert sum(o["IsCorrect"] for o in exported["Options"])==1
    # Actual file bytes, not an HTML/JSON masquerading as a download.
    import xml.etree.ElementTree as ET
    for language in ("ar","en"):
        for fmt in ("pdf","docx"):
            request=urllib.request.Request(BASE+f"/api/problems/{pid}/export?language={language}&format={fmt}",headers={"Authorization":"Bearer "+student})
            with urllib.request.urlopen(request,timeout=45) as response:
                raw=response.read()
                assert response.headers.get_content_type()==("application/pdf" if fmt=="pdf" else "application/vnd.openxmlformats-officedocument.wordprocessingml.document")
                assert response.headers.get("Cache-Control","").find("no-store")>=0
                assert len(raw)>1000
            if fmt=="pdf":
                assert raw.startswith(b"%PDF-") and b"%%EOF" in raw[-100:]
            else:
                with zipfile.ZipFile(io.BytesIO(raw)) as z:
                    assert z.testzip() is None
                    assert "[Content_Types].xml" in z.namelist() and "word/_rels/document.xml.rels" in z.namelist()
                    doc=ET.fromstring(z.read("word/document.xml"))
                    ns={"w":"http://schemas.openxmlformats.org/wordprocessingml/2006/main"}
                    assert bool(doc.findall(".//w:pPr/w:bidi",ns))==(language=="ar")
                    text=" ".join(n.text or "" for n in doc.findall(".//w:t",ns))
                    assert ("طريقة الحل" if language=="ar" else "Solution") in text
                    # Only the logo and complex fraction are images. Simple
                    # inline math and the four numeric options stay editable.
                    assert len([n for n in z.namelist() if n.startswith("word/media/")])==2
                    question = "ما نتيجة 1+1؟" if language=="ar" else "What is 1+1?"
                    normalized = text.replace("\u2066","").replace("\u2069","")
                    assert normalized.count(question)==1
                    assert "1+1=2" in normalized
                    assert any(question in "".join(n.text or "" for n in p.findall(".//w:t",ns)).replace("\u2066","").replace("\u2069","") for p in doc.findall(".//w:p",ns))
                    options=[]
                    for paragraph in doc.findall(".//w:p",ns):
                        if paragraph.find("w:pPr/w:shd",ns) is not None:
                            runs=[n.text or "" for n in paragraph.findall(".//w:t",ns)]
                            options.append("".join(runs).replace("\u2066","").replace("\u2069",""))
                    assert len(options)==4
                    assert all(any(x.startswith(f"{i}. {i}") for x in options) for i in range(1,5))
                    assert ("صحيحة" if language=="ar" else "Correct") in options[1]
                    assert len(doc.findall(".//w:shd[@w:fill='ECFDF5']",ns))==1
                    assert ("الإجابة الصحيحة" if language=="ar" else "Correct answer") not in text
    # Expiry must revoke both document metadata and actual file access even
    # when a solved attempt and a previously issued Student token still exist.
    # The database mutation is confined to the disposable CI fixture by sql().
    sql(f"""UPDATE "Users" SET "PremiumExpiresAtUtc"=now()-interval '1 day' WHERE "Id"={uid}""")
    try:
        for denied_route in (
            export_route+"?language=en",
            f"/api/problems/{pid}/export?language=ar&format=pdf",
            f"/api/problems/{pid}/export?language=en&format=docx",
        ):
            denied=expect("GET",denied_route,403,token=student)
            assert denied["Message"]=="PremiumRequired",denied
        assert list_page("solved",1,1,[pid])[0]["IsSolved"]
    finally:
        sql(f"""UPDATE "Users" SET "PremiumExpiresAtUtc"=NULL WHERE "Id"={uid}""")
    assert expect("GET",export_route+"?language=en",200,token=student)["Solution"]
    print("PASS expired Premium blocks export metadata, PDF and DOCX while preserving solved progress",flush=True)
    old_report=expect("GET",f"/api/users/premium-analytics?trackId={tid}",200,token=student)
    old_badges=expect("GET","/api/users/achievements",200,token=student)["Badges"]
    assert next(b for b in old_badges if b["Key"]==f"track_{tid}_grade_champion")["Earned"]
    assert next(b for b in old_badges if b["Key"]==f"track_{tid}_grade_scholar")["RequiredSolved"]==1
    assert next(b for b in old_badges if b["Key"]==f"track_{tid}_week_streak")["CurrentProgress"]==1
    admin_old=expect("GET",f"/api/admin/analytics/stages/{stage1}?trackId={tid}&categoryId={category}",200,token=admin)
    admin_new=expect("GET",f"/api/admin/analytics/stages/{stage1}?trackId={oid}&categoryId={category}",200,token=admin)
    assert admin_old["Summary"]["UniqueSolved"]==1 and admin_new["Summary"]["UniqueSolved"]==0
    assert admin_old["Summary"]["CorrectAttemptsInWindow"]==1 and admin_new["Summary"]["CorrectAttemptsInWindow"]==0
    expect("GET",f"/api/problems/{pid}/hints?practiceScopeId={tid}",409,token=student)
    expect("POST",f"/api/problems/{pid}/hints",409,{"Level":1,"PracticeScopeId":tid},student)
    expect("GET",f"/api/problems/{pid}/hints?practiceScopeId={oid}",409,token=student)
    assert old_report["TotalProblems"]==new_report["TotalProblems"]==1
    assert old_report["RecentAttempts"][0]["IsCorrect"] and not new_report["RecentAttempts"][0]["IsCorrect"]
    assert sum(c["ErrorNotebookProblems"] for c in old_report["Categories"])==0
    assert sum(c["ErrorNotebookProblems"] for c in new_report["Categories"])==1
    assert old_report["Attempts"]==1 and old_report["CorrectAttempts"]==1 and old_report["IncorrectAttempts"]==0
    assert new_report["Attempts"]==1 and new_report["CorrectAttempts"]==0 and new_report["IncorrectAttempts"]==1
    assert old_report["SolvedProblems"]==1 and new_report["SolvedProblems"]==0
    assert old_report["AwardedPoints"]>0 and new_report["AwardedPoints"]==0
    def validate_report(data):
        for field in ("TotalProblems","SolvedProblems","Attempts","CorrectAttempts","IncorrectAttempts","AwardedPoints"):
            assert data[field]==old_report[field],field
    measure_read("premium_analytics_nonempty",f"/api/users/premium-analytics?trackId={tid}",student,validate_report)
    filtered=expect("GET",f"/api/users/premium-analytics?trackId={tid}&days=7",200,token=student)
    assert filtered["FilterTrackNameEn"]=="Grade fixture" and filtered["WindowDays"]==7
    assert filtered["WindowStartUtc"] and filtered["FilterTrackId"]==tid
    # Verify the actual downloaded workbook carries the selected track and
    # measurement caveats, not just the JSON endpoint.
    request=urllib.request.Request(BASE+f"/api/users/premium-analytics/export.xlsx?trackId={tid}&days=7&lang=en",
        headers={"Authorization":"Bearer "+student})
    with urllib.request.urlopen(request,timeout=30) as response:
        archive=response.read()
    with zipfile.ZipFile(io.BytesIO(archive)) as book:
        xml=book.read("xl/sharedStrings.xml").decode()
        assert "Grade fixture" in xml and "Period (UTC)" in xml
        assert "Guided-session attempts" in xml and "current state" in xml
    expect("PUT","/api/users/learning-track",200,{"TrackId":oid},student)
    eligibility=expect("GET",f"/api/users/certificates/eligibility?stageId={stage1}&trackId={oid}&categoryId={category}",200,token=student)
    assert eligibility["SolvedProblems"]==0 and eligibility["IndependentSkills"]==0
    sql(f"""UPDATE "Users" SET "SubscriptionType"='Free' WHERE "Id"={uid}""")
    expect("POST","/api/users/practice/reset",409,{"StageId":stage1,"TrackId":tid},student)
    expect("PUT","/api/users/learning-track",200,{"TrackId":tid},student)
    assert expect("GET",f"/api/users/learning-tracks/{tid}/progress",200,token=student)["Solved"]==1
    assert expect("GET","/api/users/error-notebook",200,token=student)==[]
    assert expect("GET",f"/api/users/favorite/check/{pid}",200,token=student)["IsFavorite"]
    category_version=expect("GET",f"/api/problems/{pid}",200,token=student)["PracticeCycleVersion"]
    changed=expect("POST","/api/users/practice/reset",200,{"StageId":stage1,"TrackId":tid,"CategoryId":category},student)
    assert changed["ResetSolved"]==1 and changed["PreservedFavorites"]==1
    assert expect("GET",f"/api/problems/{pid}",200,token=student)["PracticeCycleVersion"]!=category_version
    expect("POST","/api/problems/submit",409,{"ProblemId":pid,"SelectedOptionId":option,"TimeSpentSeconds":4,"PracticeScopeId":tid,"PracticeCycleVersion":category_version},student)
    rejected=expect("POST","/api/users/practice/reset",409,{"StageId":stage1,"TrackId":tid,"CategoryId":category},student)
    assert rejected["Message"]=="PracticeScopeIncomplete"
    assert expect("GET",practice,200,token=student)["Items"][0]["IsSolved"] is False
    expect("PUT","/api/users/learning-track",200,{"TrackId":oid},student)
    notebook=expect("GET","/api/users/error-notebook",200,token=student)
    assert len(notebook)==1 and notebook[0]["NotebookTrackId"]==oid
    def validate_notebook(data):
        assert len(data)==1 and data[0]["Id"]==pid and data[0]["NotebookTrackId"]==oid
    measure_read("error_notebook_nonempty",f"/api/users/error-notebook?page=1&pageSize=5&stageId={stage1}",student,validate_notebook)
    archive=f"/api/users/error-notebook/{pid}/archive"
    expect("PUT",archive,409,{"IsArchived":True,"NotebookTrackId":tid},student)
    expect("PUT",archive,409,{"IsArchived":True},student)
    assert expect("GET","/api/users/error-notebook",200,token=student)==notebook
    assert expect("PUT",archive,200,{"IsArchived":True,"NotebookTrackId":oid},student)["IsArchived"]
    assert expect("GET","/api/users/error-notebook",200,token=student)==[]
    def validate_empty(data):
        assert data==[]
    measure_read("error_notebook_empty",f"/api/users/error-notebook?page=1&pageSize=5&stageId={stage1}",student,validate_empty)
    unified=f"/api/users/error-notebook?includeAllUnsolved=true&page=1&pageSize=5&stageId={stage1}"
    assert [item["Id"] for item in expect("GET",unified,200,token=student)]==[pid]
    req=urllib.request.Request(BASE+unified,headers={"Authorization":"Bearer "+student})
    with urllib.request.urlopen(req,timeout=20) as response:
        assert response.headers.get("X-Total-Count")=="1"

    assert not expect("PUT",archive,200,{"IsArchived":False,"NotebookTrackId":oid},student)["IsArchived"]
    assert len(expect("GET","/api/users/error-notebook",200,token=student))==1
    print("PASS: stale and missing notebook track rejected, correct scope archive/restore")
    again=expect("POST","/api/problems/submit",200,{"ProblemId":pid,"SelectedOptionId":option,"TimeSpentSeconds":4,"PracticeScopeId":oid},student)
    assert again["IsCorrect"] and again["PointsEarned"]==0
    assert expect("GET","/api/users/error-notebook",200,token=student)==[]
    assert expect("GET",unified,200,token=student)==[]
    assert expect("GET",f"/api/users/learning-tracks/{tid}/progress",200,token=student)["Solved"]==0
    assert expect("GET",f"/api/users/learning-tracks/{oid}/progress",200,token=student)["Solved"]==1
    # Whole-grade reset must affect the selected grade, retain global favorites
    # and permanent credit, and be safe when repeated before any new answer.
    old_version=expect("GET",f"/api/problems/{pid}",200,token=student)["PracticeCycleVersion"]
    grade_reset=expect("POST","/api/users/practice/reset",200,{"StageId":stage1,"TrackId":oid},student)
    new_version=expect("GET",f"/api/problems/{pid}",200,token=student)["PracticeCycleVersion"]
    assert old_version!=new_version
    expect("POST","/api/problems/submit",409,{"ProblemId":pid,"SelectedOptionId":option,"TimeSpentSeconds":4,"PracticeScopeId":oid,"PracticeCycleVersion":old_version},student)
    assert grade_reset["StageId"]==stage1 and grade_reset["TrackId"]==oid
    assert grade_reset.get("CategoryId") is None and grade_reset["PracticeCycleReset"] is True
    assert grade_reset["ResetSolved"]==1 and grade_reset["PreservedFavorites"]==1
    assert expect("GET",f"/api/users/learning-tracks/{oid}/progress",200,token=student)["Solved"]==0
    assert expect("GET",f"/api/users/learning-tracks/{tid}/progress",200,token=student)["Solved"]==0
    repeated=expect("POST","/api/users/practice/reset",409,{"StageId":stage1,"TrackId":oid},student)
    assert repeated["Message"]=="PracticeScopeIncomplete"
    final_version=expect("GET",f"/api/problems/{pid}",200,token=student)["PracticeCycleVersion"]
    assert final_version==new_version
    assert expect("GET",f"/api/users/favorite/check/{pid}",200,token=student)["IsFavorite"]
    assert sql(f'SELECT COUNT(*) FROM "PermanentProblemAchievements" WHERE "UserId"={uid} AND "ProblemId"={pid}')=="1"
    again=expect("POST","/api/problems/submit",200,{"ProblemId":pid,"SelectedOptionId":option,"TimeSpentSeconds":4,"PracticeScopeId":oid,"PracticeCycleVersion":final_version},student)
    assert again["IsCorrect"] and again["PointsEarned"]==0
    assert expect("GET",f"/api/users/learning-tracks/{oid}/progress",200,token=student)["Solved"]==1
    print("PASS: whole-grade restart, repeat reset and permanent rewards preserved")
    # Separate solved reset route cannot silently invoke old whole-grade logic.
    solved_reset="/api/users/practice/reset-solved"
    expect("POST","/api/users/practice/reset",400,{"StageId":stage1,"TrackId":oid,"ProblemId":pid,"SolvedOnly":True},student)
    expect("POST",solved_reset,409,{"StageId":stage1,"TrackId":tid,"ProblemId":pid},student)
    expect("POST",solved_reset,400,{"StageId":stage1,"TrackId":oid,"CategoryId":category},student)
    before_single=expect("GET",f"/api/problems/{pid}",200,token=student)["PracticeCycleVersion"]
    single=expect("POST",solved_reset,200,{"StageId":stage1,"TrackId":oid,"ProblemId":pid},student)
    assert single["SolvedOnly"] is True and single["ProblemId"]==pid and single["ResetSolved"]==1 and single["PreservedFavorites"]==1
    expect("POST",solved_reset,404,{"StageId":stage1,"TrackId":oid,"ProblemId":pid},student)
    assert expect("GET",f"/api/users/learning-tracks/{oid}/progress",200,token=student)["Solved"]==0
    assert expect("GET",f"/api/users/learning-tracks/{tid}/progress",200,token=student)["Solved"]==0
    assert expect("GET",f"/api/users/favorite/check/{pid}",200,token=student)["IsFavorite"]
    expect("POST","/api/problems/submit",409,{"ProblemId":pid,"SelectedOptionId":option,"TimeSpentSeconds":4,"PracticeScopeId":oid,"PracticeCycleVersion":before_single},student)
    version=expect("GET",f"/api/problems/{pid}",200,token=student)["PracticeCycleVersion"]
    assert expect("POST","/api/problems/submit",200,{"ProblemId":pid,"SelectedOptionId":option,"TimeSpentSeconds":4,"PracticeScopeId":oid,"PracticeCycleVersion":version},student)["PointsEarned"]==0
    bulk=expect("POST",solved_reset,200,{"StageId":stage1,"TrackId":oid},student)
    assert bulk["SolvedOnly"] is True and bulk.get("ProblemId") is None and bulk["ResetSolved"]==1
    assert expect("POST",solved_reset,200,{"StageId":stage1,"TrackId":oid},student)["ResetSolved"]==0
    assert expect("GET",f"/api/users/learning-tracks/{oid}/progress",200,token=student)["Solved"]==0
    assert sql(f'SELECT COUNT(*) FROM "PermanentProblemAchievements" WHERE "UserId"={uid} AND "ProblemId"={pid}')=="1"
    version=expect("GET",f"/api/problems/{pid}",200,token=student)["PracticeCycleVersion"]
    assert expect("POST","/api/problems/submit",200,{"ProblemId":pid,"SelectedOptionId":option,"TimeSpentSeconds":4,"PracticeScopeId":oid,"PracticeCycleVersion":version},student)["PointsEarned"]==0
    print("PASS: single and solved-list reset, stale scope and immutable rewards")

    assert sql(f'SELECT COUNT(*) FROM "UserProgresses" WHERE "UserId"={uid} AND "ProblemId"={pid}')=="3"
    assert sql(f'SELECT COUNT(DISTINCT "PracticeScopeId") FROM "ProblemAttempts" WHERE "UserId"={uid} AND "ProblemId"={pid}')=="2"
    expect("PUT",f"{root}/{oid}/publication",200,{"Revision":2,"Publish":False},admin)
    expect("PUT","/api/users/learning-track",200,{"TrackId":tid},student)
    expect("PUT","/api/users/learning-stage",200,{"StageId":stage2},student)
    assert expect("GET","/api/users/learning-track",200,token=student).get("TrackId") is None
    expect("PUT","/api/users/learning-track",200,{"TrackId":tid},student)
    expect("PUT",f"{root}/{tid}/mapping",409,{"Revision":4,"CategoryIds":[],"SkillIds":[],"ProblemIds":[]},admin)
    expect("PUT",f"{root}/{tid}/publication",200,{"Revision":4,"Publish":False},admin)
    assert expect("GET",f"/api/stages/{stage1}/tracks",200)["Items"]==[]
    assert expect("GET","/api/users/learning-track",200,token=student).get("TrackId") is None
    verify_track_free_outside_stage_pair(admin,student,uid,stage1,all_tracks)
    # Keep journey suite's original stage and fixture assumptions.
    expect("PUT","/api/users/learning-stage",200,{"StageId":stage2},student)
    expect("PUT","/api/users/learning-stage",200,{"StageId":stage1},student)
    # Disposable fixture cleanup only; the permanent ledger intentionally
    # survives removal of mutable progress and catalog objects.
    assert sql(f'SELECT COUNT(*) FROM "PermanentProblemAchievements" WHERE "UserId"={uid} AND "ProblemId"={pid}')=="1"
    sql(f'DELETE FROM "PermanentProblemAchievements" WHERE "UserId"={uid} AND "ProblemId"={pid}; DELETE FROM "ProblemAttempts" WHERE "ProblemId"={pid}; DELETE FROM "UserProgresses" WHERE "ProblemId"={pid}; DELETE FROM "Problems" WHERE "Id"={pid}; DELETE FROM "CurriculumSkills" WHERE "Id"={skill}; DELETE FROM "CurriculumDomains" WHERE "Id"={domain}')
    print("PASS: 17 unpublished tracks, validated mapping, no empty public tracks, original stage Free policy, selection and legacy stage switch")


def verify_track_free_outside_stage_pair(admin,student,uid,stage1,all_tracks):
    root="/api/admin/learning-tracks"
    stage=4
    course=next(x["Track"] for x in all_tracks if x["Track"]["StageId"]==stage and x["Track"]["Kind"]=="course")
    tid=course["Id"]
    free=expect("GET",f"/api/stages/{stage}/free-categories",200)["FreeCategoryIds"]
    assert len(free)==2
    # Three disposable populated categories outside the original stage pair.
    order=int(sql(f'SELECT MAX("Order") FROM "Categories" WHERE "StageId"={stage}'))
    categories=[]
    for i in range(3):
        categories.append(int(sql(f"""INSERT INTO "Categories" ("NameAr","NameEn","Icon","Order","StageId","DescriptionAr","DescriptionEn") VALUES ('اختبار {i}','CI topic {i}','test',{order+i+1},{stage},'','') RETURNING "Id" """).splitlines()[0]))
    domain=int(sql("""INSERT INTO "CurriculumDomains" ("StableKey","NameAr","NameEn","DescriptionAr","DescriptionEn","SortOrder","IsPublished") VALUES ('ci-track-free-three','اختبار','Test','','',0,true) RETURNING "Id" """).splitlines()[0])
    problems=[]
    skills=[]
    for i,category in enumerate(categories):
        number=i+4
        problem=expect("POST","/api/admin/problems",201,{
            "QuestionTextAr":f"اختبار الفئة {i}: ما ناتج {number}+3؟","QuestionTextEn":f"Track category {i}: what is {number}+3?",
            "DetailedSolutionAr":f"نجمع العددين فنحصل على {number+3}.","DetailedSolutionEn":f"Add the two numbers to obtain {number+3}.",
            "StageId":stage,"CategoryId":category,"Points":10,
            "Options":[{"LatexCode":str(v),"IsCorrect":v==number+3,"Order":n+1} for n,v in enumerate(range(number+1,number+5))]},admin)
        pid=problem["Id"]
        skill=int(sql(f"""INSERT INTO "CurriculumSkills" ("StableKey","DomainId","StageId","CategoryId","NameAr","NameEn","DescriptionAr","DescriptionEn","SortOrder","IsPublished") VALUES ('ci-track-free-three-{i}',{domain},{stage},{category},'جمع','Addition','','',0,true) RETURNING "Id" """).splitlines()[0])
        sql(f'INSERT INTO "CurriculumProblemSkills" ("ProblemId","SkillId","IsPrimary") VALUES ({pid},{skill},true)')
        problems.append(pid)
        skills.append(skill)
    extra=expect("POST","/api/admin/problems",201,{
        "QuestionTextAr":"اختبار الاستمرار: ما ناتج 19+3؟","QuestionTextEn":"Continuation fixture: what is 19+3?",
        "DetailedSolutionAr":"نجمع 19 و3 فنحصل على 22.","DetailedSolutionEn":"Add 19 and 3 to obtain 22.",
        "StageId":stage,"CategoryId":categories[0],"Points":10,
        "Options":[{"LatexCode":str(v),"IsCorrect":v==22,"Order":n+1} for n,v in enumerate(range(20,24))]},admin)["Id"]
    sql(f'INSERT INTO "CurriculumProblemSkills" ("ProblemId","SkillId","IsPrimary") VALUES ({extra},{skills[0]},true)')
    all_problems=problems+[extra]
    expect("PUT",f"{root}/{tid}/mapping",200,{"Revision":0,"CategoryIds":categories,"SkillIds":skills,"ProblemIds":all_problems},admin)
    expect("PUT",f"{root}/{tid}/publication",403,{"Revision":1,"Publish":True},student)
    expect("PUT",f"{root}/{tid}/publication",200,{"Revision":1,"Publish":True},admin)
    public=expect("GET",f"/api/stages/{stage}/tracks",200)["Items"]
    item=next(x for x in public if x["Id"]==tid)
    assert item["FreeProblemsCount"]==3 and item["ProblemsCount"]==4
    assert item["CategoriesCount"]==len(categories) and item["SkillsCount"]==len(skills)
    assert item["SkillsCount"]<item["ProblemsCount"]
    detail=expect("GET",f"/api/learning-tracks/{tid}",200)
    assert [x["Id"] for x in detail["Categories"] if x["IsFree"]]==categories[:2]
    assert all(set(x)<={"Id","CategoryId","TitleAr","TitleEn"} for x in detail["Examples"])
    expect("PUT","/api/users/learning-track",200,{"TrackId":tid},student)
    progress=expect("GET",f"/api/users/learning-tracks/{tid}/progress",200,token=student)
    assert {x["CategoryId"] for x in progress["Categories"] if not x["IsLocked"]}==set(categories[:2])
    for i,(category,pid) in enumerate(zip(categories,problems)):
        status=200 if i<2 else 403
        expect("GET",f"/api/users/learning-tracks/{tid}/categories/{category}/problems",status,token=student)
        expect("GET",f"/api/users/learning-tracks/{tid}/categories/{category}/problems?q=anything",status,token=student)
        expect("GET",f"/api/users/learning-tracks/{tid}/categories/{category}/next?afterProblemId={pid}",status,token=student)
        expect("GET",f"/api/problems/{pid}",status,token=student)
    route=f"/api/users/learning-tracks/{tid}/categories/{categories[0]}/next?afterProblemId={problems[0]}"
    candidate=expect("GET",route,200,token=student)
    assert candidate["HasNext"] and candidate["Problem"]["Id"]==extra and not candidate["Problem"]["RequiresRetry"]
    wrong_extra=int(sql(f'SELECT "Id" FROM "QuestionOptions" WHERE "ProblemId"={extra} AND NOT "IsCorrect" LIMIT 1'))
    correct_extra=int(sql(f'SELECT "Id" FROM "QuestionOptions" WHERE "ProblemId"={extra} AND "IsCorrect"'))
    assert not expect("POST","/api/problems/submit",200,{"ProblemId":extra,"SelectedOptionId":wrong_extra,"TimeSpentSeconds":1,"PracticeScopeId":tid},student)["IsCorrect"]
    candidate=expect("GET",route,200,token=student)
    assert candidate["HasNext"] and candidate["Problem"]["Id"]==extra and candidate["Problem"]["RequiresRetry"]
    assert expect("POST","/api/problems/submit",200,{"ProblemId":extra,"SelectedOptionId":correct_extra,"TimeSpentSeconds":1,"PracticeScopeId":tid},student)["IsCorrect"]
    finished=expect("GET",route,200,token=student)
    assert not finished["HasNext"] and finished.get("Problem") is None
    locked=problems[2]
    correct=int(sql(f'SELECT "Id" FROM "QuestionOptions" WHERE "ProblemId"={locked} AND "IsCorrect"'))
    expect("POST","/api/problems/submit",403,{"ProblemId":locked,"SelectedOptionId":correct,"TimeSpentSeconds":1,"PracticeScopeId":tid},student)
    sql(f"""UPDATE "Users" SET "SubscriptionType"='Premium',"PremiumExpiresAtUtc"=NULL WHERE "Id"={uid}""")
    assert all(not x["IsLocked"] for x in expect("GET",f"/api/users/learning-tracks/{tid}/progress",200,token=student)["Categories"])
    for category,pid in zip(categories,problems):
        expect("GET",f"/api/users/learning-tracks/{tid}/categories/{category}/problems",200,token=student)
        expect("GET",f"/api/problems/{pid}",200,token=student)
    sql(f"""UPDATE "Users" SET "SubscriptionType"='Free' WHERE "Id"={uid}""")
    assert expect("GET",f"/api/stages/{stage}/free-categories",200)["FreeCategoryIds"]==free
    expect("PUT","/api/users/learning-stage",200,{"StageId":stage1},student)
    expect("PUT",f"{root}/{tid}/publication",200,{"Revision":2,"Publish":False},admin)
    expect("PUT",f"{root}/{tid}/mapping",200,{"Revision":3,"CategoryIds":[],"SkillIds":[],"ProblemIds":[]},admin)
    sql(f'DELETE FROM "PermanentProblemAchievements" WHERE "ProblemId"={extra}; DELETE FROM "ProblemAttempts" WHERE "ProblemId"={extra}; DELETE FROM "UserProgresses" WHERE "ProblemId"={extra}')
    sql(f'DELETE FROM "Problems" WHERE "Id" IN ({",".join(map(str,all_problems))}); DELETE FROM "CurriculumSkills" WHERE "Id" IN ({",".join(map(str,skills))}); DELETE FROM "CurriculumDomains" WHERE "Id"={domain}; DELETE FROM "Categories" WHERE "Id" IN ({",".join(map(str,categories))})')
    print("PASS: exactly two populated track categories are Free, third locked, Premium all, legacy stage catalog unchanged")
