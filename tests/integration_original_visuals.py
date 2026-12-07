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
    images={"ar":png((220,20,30)),"en":png((20,100,220))}
    for lang,raw in images.items():
        sql(f'''INSERT INTO "ProblemVisualAssets" SELECT p."Id",'{scope}','{lang}',
        decode('{base64.b64encode(raw).decode()}','base64'),'{hashlib.sha256(raw).hexdigest()}',
        'Synthetic visual {lang}',1,1,{FINGERPRINT} FROM "Problems" p WHERE p."Id"={pid}''')
    return correct,wrong,images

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
    for lang in ("ar","en"):
        assert_visual(get("/api/problems/7238",premium,lang).get("SolutionVisual"),7238,"solution",lang,s[lang])
        export=get(f"/api/problems/7238/export-content?language={lang}",premium,lang)
        assert_visual(export.get("SolutionVisual"),7238,"solution",lang,s[lang])
        code,docx,_=request(f"/api/problems/7238/export?language={lang}&format=docx",premium,lang)
        assert code==200,(code,docx[:200])
        with zipfile.ZipFile(io.BytesIO(docx)) as z:
            assert any(z.read(n)==s[lang] for n in z.namelist() if n.startswith("word/media/"))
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
    print("PASS enabled visual API: locale, guest/locked, wrong/correct, exports, tamper, reset")

if __name__=="__main__":
    main()
