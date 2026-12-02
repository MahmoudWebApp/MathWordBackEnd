"""Verify shared-practice reports after the isolated journey suite, on local CI only."""
import time
import io
import urllib.request
import zipfile
import xml.etree.ElementTree as ET
from integration_learning_journey import BASE, expect, call
from integration_learning_tracks import sql

def main():
    for _ in range(60):
        try:
            if call("GET","/health/ready")[0]==200:
                break
        except Exception:
            pass
        time.sleep(1)
    else:
        raise AssertionError("Shared-practice API did not become ready")

    uid=int(sql("""SELECT "Id" FROM "Users" WHERE "Email"='stage-after-signup@mathworld.test'"""))
    tid=int(sql(f'SELECT "CurrentTrackId" FROM "Users" WHERE "Id"={uid}'))
    assert tid>0
    pid=int(sql(f'SELECT "ProblemId" FROM "LearningTrackProblems" WHERE "TrackId"={tid} ORDER BY "ProblemId" LIMIT 1'))
    route="/api/users/current-grade-report"
    opt=route+"?allowSharedPractice=true"
    token=expect("POST","/api/auth/login",200,{"Email":"stage-after-signup@mathworld.test","Password":"CI_TEST_PASSWORD_2026"})["Token"]
    expect("GET",opt,401)
    expect("GET",opt,403,token=token)
    for fmt in ("pdf","xlsx"):
        expect("GET",route+"/export."+fmt+"?allowSharedPractice=true",401)
        expect("GET",route+"/export."+fmt+"?allowSharedPractice=true",403,token=token)
    sql(f"""UPDATE "Users" SET "SubscriptionType"='Premium',"PremiumExpiresAtUtc"=NULL WHERE "Id"={uid}""")
    expect("GET",route,409,token=token)
    before=expect("GET",opt,200,token=token)
    advanced_before=expect("GET","/api/users/premium-analytics",200,token=token)
    assert before["TrackId"]==tid and before["MetricsScope"]=="CurrentTrack"
    assert before["TrackPracticeIsolationEnabled"] is False
    assert before["ProgressScope"]=="SharedStagePracticeCycle"
    assert before["HistoryScope"]=="SharedPracticeAndRecordedTrackAttempts"
    correct=int(sql(f'SELECT "Id" FROM "QuestionOptions" WHERE "ProblemId"={pid} AND "IsCorrect" LIMIT 1'))
    # The fixture's exam results must not become practice results.
    assert sql(f'SELECT count(*) FROM "UserProgresses" WHERE "UserId"={uid} AND "ProblemId"={pid} AND "PracticeScopeId"=0 AND "IsSolved"')=="0"
    answer=expect("POST","/api/problems/submit",200,{"ProblemId":pid,"SelectedOptionId":correct,"TimeSpentSeconds":2,"PracticeScopeId":0},token)
    assert answer["IsCorrect"]
    after=expect("GET",opt,200,token=token)
    assert after["Solved"]==before["Solved"]+1,after
    assert after["Attempts"]==before["Attempts"]+1,after
    advanced_after=expect("GET","/api/users/premium-analytics",200,token=token)
    assert advanced_after["Attempts"]==advanced_before["Attempts"]+1,(advanced_before,advanced_after)
    assert advanced_after["CorrectAttempts"]==advanced_before["CorrectAttempts"]+1,(advanced_before,advanced_after)
    assert any(a["ProblemId"]==pid and a["Source"]=="shared-practice" for a in after["RecentAttempts"]),after
    # A lightweight read must keep every numerical result identical while
    # omitting history. Exercise the real HTTP controller against CI PostgreSQL.
    import json
    started=time.perf_counter()
    summary=expect("GET",opt+"&includeRecent=false",200,token=token)
    summary_ms=(time.perf_counter()-started)*1000
    started=time.perf_counter()
    full=expect("GET",opt,200,token=token)
    full_ms=(time.perf_counter()-started)*1000
    assert summary["RecentAttempts"]==[],summary
    assert full["RecentAttempts"],full
    assert {k:v for k,v in summary.items() if k!="RecentAttempts"}=={k:v for k,v in full.items() if k!="RecentAttempts"},(summary,full)
    size=lambda obj:len(json.dumps(obj,ensure_ascii=False,separators=(",",":")).encode("utf-8"))
    assert size(summary)<size(full)
    print(f"PASS: lightweight grade summary preserves all aggregates; local CI sample {size(full)} -> {size(summary)} bytes, full {full_ms:.1f} ms / summary {summary_ms:.1f} ms (single sample, not a production benchmark)")

    # In shared practice the favorite row itself holds the current flags.
    # Isolated practice remains covered by integration_learning_tracks.py.
    expect("POST","/api/users/favorite/toggle",200,{"ProblemId":pid,"IsFavorite":True},token)
    favorites=expect("GET","/api/users/favorites?page=1&pageSize=5",200,token=token)
    favorite=next(row for row in favorites if row["Id"]==pid)
    assert favorite["IsSolved"] and favorite["HasAttempted"],favorite
    expect("POST","/api/users/favorite/toggle",200,{"ProblemId":pid,"IsFavorite":False},token)
    ns={"s":"http://schemas.openxmlformats.org/spreadsheetml/2006/main"}
    def download(fmt, lang):
        endpoint=route+"/export."+fmt
        query=f"?lang={lang}&allowSharedPractice=true&trackId={tid}&stageId={after['StageId']}"
        req=urllib.request.Request(BASE+endpoint+query,headers={"Authorization":"Bearer "+token})
        with urllib.request.urlopen(req,timeout=40) as response:
            assert response.headers["Cache-Control"]=="no-store" or "no-store" in response.headers["Cache-Control"]
            return response.read()
    for fmt in ("pdf","xlsx"):
        endpoint=route+"/export."+fmt
        expect("GET",endpoint,409,token=token)
        expect("GET",endpoint+"?allowSharedPractice=true&trackId=0",409,token=token)
        expect("GET",endpoint+"?allowSharedPractice=true&stageId=0",409,token=token)
        expect("GET",endpoint+"?allowSharedPractice=true&lang=fr",400,token=token)
    for lang in ("ar","en"):
        pdf=download("pdf",lang)
        assert pdf.startswith(b"%PDF-") and len(pdf)>1000
        with zipfile.ZipFile(io.BytesIO(download("xlsx",lang))) as workbook:
            root=ET.fromstring(workbook.read("xl/worksheets/sheet1.xml"))
            def number(cell):
                node=root.find(f".//s:c[@r='{cell}']/s:v",ns)
                assert node is not None,cell
                return float(node.text)
            for cell, key in (("A6","Solved"),("C6","ProblemsCount"),("E6","Attempts"),("G6","Points")):
                assert number(cell)==after[key],(lang,cell,number(cell),after[key])
            for cell,key in (("B8","CompletionPercent"),("D8","AccuracyPercent")):
                assert abs(number(cell)*100-after[key])<1e-8
            for row, category in enumerate(after["Categories"],13):
                for col,key in (("B","ProblemsCount"),("C","Solved"),("D","Mastered"),("F","Attempts"),("G","Correct"),("I","Points")):
                    assert number(f"{col}{row}")==category[key],(lang,row,key)
    print("PASS: shared practice reports and bilingual PDF/XLSX exports share real current-grade data; Excel numbers match JSON; Premium and scope guards preserved.")

    # A selected grade may restart its own scope-zero questions without
    # switching all existing students to a new practice scope.
    reset="/api/users/practice/reset-solved"
    payload={"StageId":after["StageId"],"TrackId":tid}
    other=int(sql(f'SELECT "Id" FROM "LearningTracks" WHERE "StageId"={after["StageId"]} AND "Id"<>{tid} ORDER BY "Id" LIMIT 1'))
    assert sql(f'SELECT count(*) FROM "LearningTrackProblems" WHERE "ProblemId"={pid} AND "TrackId"<>{tid}')=="0"
    expect("POST",reset,409,dict(payload,TrackId=other,ProblemId=pid),token)
    expect("POST","/api/users/favorite/toggle",200,{"ProblemId":pid,"IsFavorite":True},token)
    def state():
        return sql(f'SELECT "IsSolved"::int || \'/\' || "Attempts" || \'/\' || "IsFavorite"::int FROM "UserProgresses" WHERE "UserId"={uid} AND "ProblemId"={pid} AND "PracticeScopeId"=0')
    def lifetime():
        return sql(f'SELECT count(*) FROM "PermanentProblemAchievements" WHERE "UserId"={uid} AND "ProblemId"={pid}')
    old_state=state()
    old_lifetime=lifetime()
    assert old_state.startswith("1/") and old_state.endswith("/1") and old_lifetime=="1"
    old_version=expect("GET",f"/api/problems/{pid}",200,token=token)["PracticeCycleVersion"]
    # A second grade mapping (even a draft) makes shared reset ambiguous.
    sql(f'INSERT INTO "LearningTrackProblems" ("TrackId","ProblemId") VALUES ({other},{pid})')
    try:
        for body in (dict(payload,ProblemId=pid),payload):
            expect("POST",reset,409,body,token)
            assert state()==old_state and lifetime()==old_lifetime
            assert expect("GET",f"/api/problems/{pid}",200,token=token)["PracticeCycleVersion"]==old_version
    finally:
        sql(f'DELETE FROM "LearningTrackProblems" WHERE "TrackId"={other} AND "ProblemId"={pid}')
    single=expect("POST",reset,200,dict(payload,ProblemId=pid),token)
    assert single["ResetSolved"]==1 and single["PreservedFavorites"]==1
    assert state()=="0/0/1" and lifetime()==old_lifetime
    assert expect("GET",opt,200,token=token)["Solved"]==before["Solved"]
    expect("POST",reset,404,dict(payload,ProblemId=pid),token)
    expect("POST","/api/problems/submit",409,{"ProblemId":pid,"SelectedOptionId":correct,"TimeSpentSeconds":2,"PracticeScopeId":0,"PracticeCycleVersion":old_version},token)
    version=expect("GET",f"/api/problems/{pid}",200,token=token)["PracticeCycleVersion"]
    again=expect("POST","/api/problems/submit",200,{"ProblemId":pid,"SelectedOptionId":correct,"TimeSpentSeconds":2,"PracticeScopeId":0,"PracticeCycleVersion":version},token)
    assert again["IsCorrect"] and again["PointsEarned"]==0 and lifetime()==old_lifetime
    bulk=expect("POST",reset,200,payload,token)
    assert bulk["ResetSolved"]>=1 and state()=="0/0/1" and lifetime()==old_lifetime
    assert expect("POST",reset,200,payload,token)["ResetSolved"]==0
    print("PASS: shared grade single and bulk reset, overlap rejection, stale scope and permanent credit")


if __name__=="__main__":
    main()
