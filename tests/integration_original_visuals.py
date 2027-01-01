#!/usr/bin/env python3
"""Runtime visual contract on disposable CI only; all content is synthetic."""
import base64
import hashlib
import io
import json
import os
import struct
import subprocess
import urllib.request
import urllib.error
import zipfile
import zlib
from integration_problem_history import (
    BASE, ADMIN_EMAIL, ADMIN_PASSWORD, expect, make_question, student,
    submit, token_of, wait_ready,
)

def sql(s):
    return subprocess.run(["psql","-h","127.0.0.1","-p","5432","-U","postgres","-d","mathworld_ci","-X","-v","ON_ERROR_STOP=1","-At","-c",s],
                          check=True,timeout=20,capture_output=True,text=True).stdout.strip()

def png(rgb):
    def chunk(t,b):
        return struct.pack(">I",len(b))+t+b+struct.pack(">I",zlib.crc32(t+b)&0xffffffff)
    return (b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",1,1,8,2,0,0,0))
            +chunk(b"IDAT",zlib.compress(b"\0"+bytes(rgb)))+chunk(b"IEND",b""))

def request(path, token=None, lang="en"):
    headers={"Accept-Language":lang,"X-Language":lang}
    if token: headers["Authorization"]="Bearer "+token
    req=urllib.request.Request(BASE+path,headers=headers)
    try:
        with urllib.request.urlopen(req,timeout=25) as res:
            return res.status,res.read(),res.headers
    except urllib.error.HTTPError as e:
        return e.code,e.read(),e.headers

def get(path,token=None,lang="en",status=200):
    code,raw,headers=request(path,token,lang)
    assert code==status,(path,code,raw[:250])
    assert "no-store" in headers.get("Cache-Control","") or status!=200,(path,headers)
    body=json.loads(raw)
    return body.get("Data",body)

def assert_visual(value,pid,scope,lang,expected):
    assert value is not None,(pid,scope,lang,"missing visual")
    assert (value["ProblemId"],value["Scope"],value["Locale"],value["Width"],value["Height"])==(pid,scope,lang,1,1),value
    assert base64.b64decode(value["PngBase64"],validate=True)==expected
    assert value["AltText"]

FINGERPRINT = '''md5(concat_ws(':',
 md5(coalesce(p."TitleAr",'')),md5(coalesce(p."TitleEn",'')),
 md5(coalesce(p."QuestionTextAr",'')),md5(coalesce(p."QuestionTextEn",'')),
 md5(coalesce(p."DetailedSolutionAr",'')),md5(coalesce(p."DetailedSolutionEn",'')),
 coalesce((SELECT string_agg(o."Order"::text||':'||md5(coalesce(o."LatexCode",''))||':'||
 CASE WHEN o."IsCorrect" THEN '1' ELSE '0' END, ',' ORDER BY o."Order",o."Id")
 FROM "QuestionOptions" o WHERE o."ProblemId"=p."Id"),'')))'''

def seed(admin,pid,category,scope):
    # Fixed allowlisted IDs are created only in this empty, disposable CI DB.
    assert sql(f'SELECT count(*) FROM "Problems" WHERE "Id"={pid}')=="0"
    sql(f"""SELECT setval(pg_get_serial_sequence('"Problems"','Id'),{pid-1},true)""")
    data=make_question(pid)
    data["CategoryId"]=category
    created=expect("POST","/api/admin/problems",201,data,admin)
    assert created["Id"]==pid,created
    detail=expect("GET",f"/api/problems/{pid}",200,token=admin)
    correct=next(o["Id"] for o in detail["Options"] if o["IsCorrect"])
    wrong=next(o["Id"] for o in detail["Options"] if not o["IsCorrect"])
    return correct,wrong,seed_visual(pid,scope)


def seed_visual(pid,scope):
    # Distinct colors ensure that a question cannot be mistaken for a solution.
    images=({"ar":png((220,20,30)),"en":png((20,100,220))} if scope=="question"
            else {"ar":png((30,180,60)),"en":png((160,40,180))})
    for lang,raw in images.items():
        sql(f'''INSERT INTO "ProblemVisualAssets" SELECT p."Id",'{scope}','{lang}',
        decode('{base64.b64encode(raw).decode()}','base64'),'{hashlib.sha256(raw).hexdigest()}',
        'Synthetic visual {lang}',1,1,{FINGERPRINT} FROM "Problems" p WHERE p."Id"={pid}''')
    return images


def verify_sessions_and_exams(admin,free,premium,solution,dual_question):
    from uuid import uuid4
    # Exactly five synthetic questions in a newly published test grade.
    # All five have question visuals; 7238 also has a solution visual.
    images={7238:dual_question}
    for pid in (7214,7216,7223,7226):
        _,_,images[pid]=seed(admin,pid,1,"question")
    ids=list(images)
    ids_sql=",".join(map(str,ids))
    domain=int(sql("""INSERT INTO "CurriculumDomains" ("StableKey","NameAr","NameEn","DescriptionAr","DescriptionEn","SortOrder","IsPublished")
        VALUES ('ci-visual-domain','اختبار','CI visual','','',0,true) RETURNING "Id" """).splitlines()[0])
    skill=int(sql(f"""INSERT INTO "CurriculumSkills" ("StableKey","DomainId","StageId","CategoryId","NameAr","NameEn","DescriptionAr","DescriptionEn","SortOrder","IsPublished")
        VALUES ('ci-visual-skill',{domain},1,1,'اختبار','CI visual','','',0,true) RETURNING "Id" """).splitlines()[0])
    sql(f'''INSERT INTO "CurriculumProblemSkills" ("ProblemId","SkillId","IsPrimary")
        SELECT "Id",{skill},true FROM "Problems" WHERE "Id" IN ({ids_sql})''')
    root="/api/admin/learning-tracks"
    track=next(x["Track"] for x in expect("GET",root,200,token=admin)["Items"] if x["Track"]["StageId"]==1)
    tid=track["Id"]
    mapped=expect("PUT",f"{root}/{tid}/mapping",200,{"Revision":track["Revision"],"CategoryIds":[1],"SkillIds":[skill],"ProblemIds":ids},admin)
    expect("PUT",f"{root}/{tid}/publication",200,{"Revision":mapped["Revision"],"Publish":True},admin)
    for token in (free,premium):
        expect("PUT","/api/users/learning-track",200,{"TrackId":tid},token)
    answers={int(p):int(o) for p,o in (x.split(":") for x in sql(f'''SELECT "ProblemId"||':'||"Id" FROM "QuestionOptions"
        WHERE "ProblemId" IN ({ids_sql}) AND "IsCorrect"''').splitlines())}
    assert set(answers)==set(ids)
    def question(q):
        pid=q["Id"]
        assert pid in ids and q.get("SolutionVisual") is None
        assert all("IsCorrect" not in o for o in q["Options"])
        if pid in images:
            assert_visual(q.get("QuestionVisual"),pid,"question","en",images[pid]["en"])
            ordered=[int(x) for x in sql(f'''SELECT "Id" FROM "QuestionOptions" WHERE "ProblemId"={pid} ORDER BY "Order","Id"''').splitlines()]
            assert [o["Id"] for o in q["Options"]]==ordered
        else:
            assert q.get("QuestionVisual") is None
    sessions="/api/users/learning-sessions"
    expect("POST",sessions+"/start",403,{"RequestId":str(uuid4()),"Kind":"daily","Count":5},free)
    for kind in ("practice","daily"):
        token=free if kind=="practice" else premium
        other=premium if kind=="practice" else free
        args={"RequestId":str(uuid4()),"Kind":kind,"Count":5}
        if kind=="practice": args["CategoryId"]=1
        session=expect("POST",sessions+"/start",200,args,token)
        route=sessions+"/"+session["Id"]
        get(route,other,status=404)
        visited=set()
        for pos in range(5):
            q=get(route,token)["CurrentQuestion"]
            question(q)
            pid=q["Id"]; visited.add(pid)
            wrong=next(o["Id"] for o in q["Options"] if o["Id"]!=answers[pid])
            data={"RequestId":str(uuid4()),"Position":pos,"ProblemId":pid,"SelectedOptionId":wrong}
            w=expect("POST",route+"/answer",200,data,token)
            assert not w["IsCorrect"] and w.get("SolutionVisual") is None
            data.update(RequestId=str(uuid4()),SelectedOptionId=answers[pid])
            result=expect("POST",route+"/answer",200,data,token)
            assert result["IsCorrect"] and result["Completed"]==pos+1
            if pid==7238:
                v=result.get("SolutionVisual")
                assert v is not None and v["Locale"] in ("ar","en")
                assert_visual(v,pid,"solution",v["Locale"],solution[v["Locale"]])
            else: assert result.get("SolutionVisual") is None
        assert visited==set(ids)
        assert get(route,token)["IsComplete"]
        print("PASS visual session",kind,flush=True)
    exams="/api/users/custom-exams"
    args={"RequestId":str(uuid4()),"CategoryId":1,"Count":5}
    expect("POST",exams+"/start",403,args,free)
    e=expect("POST",exams+"/start",200,args,premium)
    route=exams+"/"+e["Id"]
    get(route,free,status=404)
    for pos in range(5):
        q=get(route,premium)["CurrentQuestion"]
        question(q)
        expect("POST",route+"/answer",200,{"Position":pos,"OptionId":answers[q["Id"]]},premium)
    expect("POST",route+"/finish",200,token=premium)
    final=get(route,premium)
    assert final["Score"]==5 and len(final["Review"])==5
    for row in final["Review"]: question(row["Question"])
    # Simulate only a legacy fixture snapshot with reordered options.
    # The answers are IDs, so the already-computed score must stay intact.
    ix=next(i for i,row in enumerate(final["Review"]) if row["Question"]["Id"] in images)
    exam_id=str(uuid4()) if not e["Id"] else str(e["Id"])
    from uuid import UUID
    exam_id=str(UUID(exam_id))
    sql(f'''UPDATE "CustomExams" SET "QuestionsJson"=jsonb_set("QuestionsJson"::jsonb,
        '{{Questions,{ix},Options}}', (SELECT jsonb_agg(opt ORDER BY ord DESC)
        FROM jsonb_array_elements("QuestionsJson"::jsonb #> '{{Questions,{ix},Options}}') WITH ORDINALITY AS a(opt,ord)))::text
        WHERE "Id"='{exam_id}' ''')
    old=get(route,premium)
    assert old["Score"]==5 and old["Review"][ix]["Question"].get("QuestionVisual") is None
    assert old["Review"][ix]["Question"]["Options"]==list(reversed(final["Review"][ix]["Question"]["Options"]))
    print("PASS visual exam, review, legacy order rejection and ownership",flush=True)



def verify_dutch_preview(admin, question, solution):
    """Actual HTTP learner journey using only CI-created records and the v037 view."""
    from pathlib import Path
    root = Path(__file__).resolve().parents[1] / "tools" / "nl022"
    staging = (root / "staging.sql").read_text(encoding="utf-8")
    # Use the same table constraints and source-bound view as the real importer,
    # not a permissive mock. Only the 7,080-row production-sized import is omitted.
    ddl = staging.split("CREATE TEMP TABLE incoming", 1)[0].replace("\\set ON_ERROR_STOP on\n", "")
    finish = (root / "finish_v037.sql").read_text(encoding="utf-8")
    start = finish.index("CREATE OR REPLACE VIEW mathsuper_nl.approved_content AS")
    end = finish.index("-- Validate the actual target snapshot", start)
    sql(ddl + finish[start:end] + "COMMIT;")
    learner = student(803)
    expect("PUT", "/api/users/learning-stage", 200, {"StageId": 1}, learner)
    for pid, scope, images, blocked in ((7212, "question", question, True), (7238, "solution", solution, False)):
        replacement = png((245, 180, 15))
        payload = {
            "Title": f"NL QA opgave {pid}", "Question": "Kies het juiste getal.",
            "Solution": "Het juiste getal is één.", "ImageFlags": [],
            "Alt": [{"scope": scope, "locale_ref": lang,
                     "alt_text_source": f"Synthetic visual {lang}",
                     "alt_text_nl": "Nederlandse testafbeelding"} for lang in ("ar", "en")],
            "Visuals": {scope: {"SourceArSha256": hashlib.sha256(images["ar"]).hexdigest(),
                                "SourceEnSha256": hashlib.sha256(images["en"]).hexdigest(),
                                "Sha256": hashlib.sha256(replacement).hexdigest(),
                                "Width": 1, "Height": 1,
                                "PngBase64": base64.b64encode(replacement).decode()}},
        }
        encoded = json.dumps(payload, ensure_ascii=True).encode().hex()
        sql(f'''INSERT INTO mathsuper_nl.content(kind,id,blocked,payload)
            SELECT 'Problems',p."Id",{str(blocked).lower()},
              convert_from(decode('{encoded}','hex'),'UTF8')::jsonb ||
                jsonb_build_object('StageId',p."StageId",'CategoryId',p."CategoryId",
                  'SourceFingerprint',{FINGERPRINT},
                  'Options',(SELECT jsonb_object_agg(o."Id"::text,o."LatexCode")
                    FROM "QuestionOptions" o WHERE o."ProblemId"=p."Id"))
            FROM "Problems" p WHERE p."Id"={pid}''')
    for kind in ("EducationalStages", "Categories"):
        sql(f"""INSERT INTO mathsuper_nl.content(kind,id,blocked,payload,approved)
            VALUES ('{kind}',1,false,jsonb_build_object('Name','NL QA {kind}','Description','Test'),true)""")
    route = "/api/problems/7238"
    en = get(route, learner, "en")
    pending = get(route, learner, "nl")
    assert pending["Title"] == en["Title"] and pending["QuestionText"] == en["QuestionText"]
    sql("UPDATE mathsuper_nl.content SET approved=true WHERE kind='Problems' AND id=7238")
    data = get(route, learner, "nl")
    assert data["Title"] == "NL QA opgave 7238" and data["QuestionText"] == "Kies het juiste getal."
    assert data["StageName"] == "NL QA EducationalStages" and data["CategoryName"] == "NL QA Categories"
    assert data.get("SolutionVisual") is None and data.get("DetailedSolution") is None
    assert data.get("CorrectOptionId") is None and all(o.get("IsCorrect") is None for o in data["Options"])
    assert [o["Id"] for o in data["Options"]] == [o["Id"] for o in en["Options"]]
    for lang in ("ar", "en"):
        assert not get(route, learner, lang)["Title"].startswith("NL QA")
    blocked = get("/api/problems/7212", learner, "nl")
    assert not blocked["Title"].startswith("NL QA")
    assert_visual(blocked["QuestionVisual"],7212,"question","en",question["en"])
    get("/api/problems/7290",learner,"nl",status=403)
    correct = int(sql('''SELECT "Id" FROM "QuestionOptions" WHERE "ProblemId"=7238 AND "IsCorrect"'''))
    wrong = next(o["Id"] for o in data["Options"] if o["Id"] != correct)
    def answer(option):
        req = urllib.request.Request(BASE + "/api/problems/submit", method="POST",
            headers={"Authorization":"Bearer " + learner,"Content-Type":"application/json",
                     "Accept-Language":"nl-NL","X-Language":"nl-NL"},
            data=json.dumps({"ProblemId":7238,"SelectedOptionId":option,"TimeSpentSeconds":5}).encode())
        with urllib.request.urlopen(req,timeout=25) as response:
            assert response.status == 200
            return json.load(response)["Data"]
    failed = answer(wrong)
    assert not failed["IsCorrect"] and failed.get("DetailedSolution") is None and failed.get("SolutionVisual") is None
    assert failed.get("CorrectOptionId") is None
    passed = answer(correct)
    assert passed["IsCorrect"] and passed["CorrectOptionId"] == correct
    assert passed["DetailedSolution"] == "Het juiste getal is één."
    assert_visual(passed["SolutionVisual"],7238,"solution","nl",png((245,180,15)))
    assert passed["SolutionVisual"]["AltText"] == "Nederlandse testafbeelding"
    assert_visual(get(route,learner,"nl")["SolutionVisual"],7238,"solution","nl",png((245,180,15)))
    sql('''UPDATE "Problems" SET "QuestionTextEn"="QuestionTextEn"||' stale test' WHERE "Id"=7238''')
    stale = get(route,learner,"nl")
    assert not stale["Title"].startswith("NL QA") and stale.get("SolutionVisual") is None
    sql('''UPDATE "Problems" SET "QuestionTextEn"=left("QuestionTextEn", length("QuestionTextEn")-length(' stale test')) WHERE "Id"=7238''')
    assert get(route,learner,"nl")["Title"] == "NL QA opgave 7238"
    print("PASS Dutch API: approval, AR/EN/blocked fallback, lock, option identity, wrong/correct reveal, localized binary and stale fingerprint",flush=True)


def main():
    assert BASE=="http://127.0.0.1:5063"
    assert os.getenv("PGHOST")=="127.0.0.1" and os.getenv("PGDATABASE")=="mathworld_ci"
    assert os.getenv("GITHUB_ACTIONS")=="true"
    assert sql("SELECT current_database()||':'||current_user||':'||inet_server_port()")=="mathworld_ci:postgres:5432"
    wait_ready()
    admin=token_of(expect("POST","/api/auth/login",200,{"Email":ADMIN_EMAIL,"Password":ADMIN_PASSWORD}))
    free=student(801); premium=student(802)
    for t in (free,premium):
        expect("PUT","/api/users/learning-stage",200,{"StageId":1},t)
    sql('''UPDATE "Users" SET "SubscriptionType"='Premium' WHERE "Email"='learner-ci-802@mathworld.test' ''')
    sql('''CREATE TABLE "ProblemVisualAssets" (
      "ProblemId" integer NOT NULL REFERENCES "Problems"("Id") ON DELETE CASCADE,
      "Scope" text NOT NULL CHECK ("Scope" IN ('question','solution')),
      "Locale" text NOT NULL CHECK ("Locale" IN ('ar','en')),
      "Png" bytea NOT NULL CHECK (octet_length("Png") BETWEEN 33 AND 128000),
      "Sha256" text NOT NULL CHECK ("Sha256" ~ '^[0-9a-f]{64}$'),
      "AltText" text NOT NULL CHECK (length(btrim("AltText")) BETWEEN 1 AND 500 AND length("AltText")<=500),
      "Width" integer NOT NULL CHECK ("Width" BETWEEN 1 AND 2048),
      "Height" integer NOT NULL CHECK ("Height" BETWEEN 1 AND 2048),
      "ContentFingerprint" text NOT NULL CHECK ("ContentFingerprint" ~ '^[0-9a-f]{32}$'),
      PRIMARY KEY ("ProblemId","Scope","Locale"))''')
    _,_,q=seed(admin,7212,1,"question")
    correct,wrong,s=seed(admin,7238,1,"solution")
    _,_,locked=seed(admin,7290,3,"question")
    verify_dutch_preview(admin,q,s)
    for lang in ("ar","en"):
        d=get("/api/problems/7212",free,lang)
        assert_visual(d.get("QuestionVisual"),7212,"question",lang,q[lang])
        assert d.get("SolutionVisual") is None
        assert get("/api/problems/7238",premium,lang).get("SolutionVisual") is None
    guest=get("/api/problems/7212")
    assert guest.get("QuestionVisual") is None and guest.get("SolutionVisual") is None
    get("/api/problems/7290",free,status=403)
    assert_visual(get("/api/problems/7290",premium).get("QuestionVisual"),7290,"question","en",locked["en"])
    code,body=submit(premium,7238,wrong)
    assert code==200 and not body["Data"]["IsCorrect"] and body["Data"].get("SolutionVisual") is None
    assert get("/api/problems/7238",premium).get("SolutionVisual") is None
    get("/api/problems/7238/export-content?language=en",premium,status=403)
    code,body=submit(premium,7238,correct)
    assert code==200 and body["Data"]["IsCorrect"] and body["Data"].get("SolutionVisual"),(code,body)
    # v040 catalog expects both scopes. A missing question asset must fail closed.
    missing=get("/api/problems/7238/export-content?language=en",premium,status=409)
    assert missing["Message"]=="ExportDiagramUnavailable",missing
    dual_question=seed_visual(7238,"question")
    for lang in ("ar","en"):
        detail=get("/api/problems/7238",premium,lang)
        assert_visual(detail.get("QuestionVisual"),7238,"question",lang,dual_question[lang])
        assert_visual(detail.get("SolutionVisual"),7238,"solution",lang,s[lang])
        export=get(f"/api/problems/7238/export-content?language={lang}",premium,lang)
        assert_visual(export.get("QuestionVisual"),7238,"question",lang,dual_question[lang])
        assert_visual(export.get("SolutionVisual"),7238,"solution",lang,s[lang])
        code,docx,_=request(f"/api/problems/7238/export?language={lang}&format=docx",premium,lang)
        assert code==200,(code,docx[:200])
        with zipfile.ZipFile(io.BytesIO(docx)) as z:
            media=[z.read(n) for n in z.namelist() if n.startswith("word/media/")]
            assert s[lang] in media and dual_question[lang] in media
        code,pdf,_=request(f"/api/problems/7238/export?language={lang}&format=pdf",premium,lang)
        assert code==200 and pdf.startswith(b"%PDF-"),(code,pdf[:200])
    sql('''UPDATE "ProblemVisualAssets" SET "Sha256"=repeat('0',64) WHERE "ProblemId"=7212 AND "Locale"='en' ''')
    assert get("/api/problems/7212",free,"en").get("QuestionVisual") is None
    assert_visual(get("/api/problems/7212",free,"ar").get("QuestionVisual"),7212,"question","ar",q["ar"])
    sql('''UPDATE "Problems" SET "QuestionTextAr"="QuestionTextAr"||' test mutation' WHERE "Id"=7212''')
    assert get("/api/problems/7212",free,"ar").get("QuestionVisual") is None
    # Reset is only allowed after the entire category has been completed.
    rejected=expect("POST","/api/users/practice/reset",409,{"StageId":1,"CategoryId":1},premium)
    assert rejected["Message"]=="PracticeScopeIncomplete"
    assert_visual(get("/api/problems/7238",premium).get("SolutionVisual"),7238,"solution","en",s["en"])
    # The disposable category may contain baseline seed questions as well.
    remaining=sql('''SELECT p."Id"||':'||o."Id" FROM "Problems" p
        JOIN "QuestionOptions" o ON o."ProblemId"=p."Id" AND o."IsCorrect"
        WHERE p."StageId"=1 AND p."CategoryId"=1 ORDER BY p."Id"''').splitlines()
    for row in remaining:
        pid,oid=map(int,row.split(":"))
        if not get(f"/api/problems/{pid}",premium).get("IsSolved"):
            code,body=submit(premium,pid,oid)
            assert code==200 and body["Data"]["IsCorrect"],(pid,code,body)
    expect("POST","/api/users/practice/reset",200,{"StageId":1,"CategoryId":1},premium)
    assert get("/api/problems/7238",premium).get("SolutionVisual") is None
    print("PASS enabled visual API: locale, guest/locked, wrong/correct, exports, tamper, reset",flush=True)
    verify_sessions_and_exams(admin,free,premium,s,dual_question)

if __name__=="__main__":
    main()
