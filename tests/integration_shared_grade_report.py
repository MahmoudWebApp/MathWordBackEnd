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
    assert any(a["ProblemId"]==pid and a["Source"]=="shared-practice" for a in after["RecentAttempts"]),after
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

if __name__=="__main__":
    main()
