#!/usr/bin/env python3
"""Smoke/integration tests exclusively against disposable local PostgreSQL."""
import json
import os
import time
import urllib.error
import urllib.request

BASE = os.getenv("MATHWORLD_TEST_BASE_URL", "http://127.0.0.1:5052")
assert BASE.startswith(("http://localhost:", "http://127.0.0.1:")), (
    "This test must never run against a remotely hosted API"
)


def call(method, route, payload=None, token=None):
    headers = {"Accept": "application/json"}
    if token:
        headers["Authorization"] = "Bearer " + token
    data = json.dumps(payload).encode() if payload is not None else None
    if data is not None:
        headers["Content-Type"] = "application/json"
    req = urllib.request.Request(BASE + route, data=data,
                                 headers=headers, method=method)
    start = time.monotonic()
    status = None
    try:
        with urllib.request.urlopen(req, timeout=20) as response:
            status = response.status
            raw = response.read()
            return status, {} if status == 204 and not raw else json.loads(raw)
    except urllib.error.HTTPError as error:
        status = error.code
        raw = error.read()
        return status, json.loads(raw) if raw else {}
    finally:
        # Local disposable fixtures only. Never log tokens, bodies, query
        # strings or credentials. Individual samples are not production SLAs.
        if os.getenv("MATHWORLD_TEST_TIMINGS") == "1":
            import re
            route_template = re.sub(r"/[0-9]+(?=/|$)", "/:id", route.split("?", 1)[0])
            print("CI_LATENCY " + json.dumps({
                "method": method, "route": route_template,
                "authenticated": token is not None, "status": status,
                "elapsed_ms": round((time.monotonic() - start) * 1000, 1),
            }), flush=True)


def expect(method, route, status, payload=None, token=None):
    actual, envelope = call(method, route, payload, token)
    assert actual == status, (method, route, status, actual, envelope)
    return envelope.get("Data", envelope)


def main():
    for attempt in range(90):
        try:
            status, body = call("GET", "/health/ready")
            if status == 200 and body["status"] == "ready":
                assert body.get("database") == "available", body
                assert body.get("schema") == "current", body
                break
        except Exception:
            pass
        time.sleep(1)
    else:
        raise AssertionError("Local API did not become ready")

    stages = expect("GET", "/api/stages", 200)
    assert len(stages) >= 2
    stage1, stage2 = stages[0]["Id"], stages[1]["Id"]

    registered = expect("POST", "/api/auth/register", 201, {
        "FullName": "Learning Journey Test Learner",
        "Email": "journey-learner@mathworld.test",
        "Password": "CI_TEST_PASSWORD_2026",
        "StageId": stage1
    })
    # The registration form no longer chooses a stage. New accounts keep
    # CurrentStageId=null and complete onboarding as authenticated learners.
    stage_later = {
        "FullName": "Choose Stage After Signup",
        "Email": "stage-after-signup@mathworld.test",
        "Password": "CI_TEST_PASSWORD_2026"
    }
    new_student = expect("POST", "/api/auth/register", 201, stage_later)
    assert new_student.get("CurrentStageId") is None, new_student
    stage_token = new_student["Token"]
    before_choice = expect("GET", "/api/users/learning-stage", 200,
                           token=stage_token)
    assert before_choice.get("StageId") is None, before_choice
    assert before_choice["HasSelectedStage"] is False, before_choice
    # Existing suite already verifies login later. Avoid exceeding its
    # short-window auth rate limit with an extra test login.
    chosen = expect("PUT", "/api/users/learning-stage", 200,
                    {"StageId": stage2}, stage_token)
    assert chosen["StageId"] == stage2, chosen
    assert expect("GET", "/api/users/learning-stage", 200,
                  token=stage_token)["StageId"] == stage2
    invalid = dict(stage_later)
    invalid["Email"] = "invalid-stage@mathworld.test"
    invalid["StageId"] = 999999
    assert call("POST", "/api/auth/register", invalid)[0] == 400
    token = registered["Token"]
    assert registered["CurrentStageId"] == stage1
    assert expect("GET", "/api/users/learning-stage", 200, token=token)["StageId"] == stage1
    assert expect("GET", "/api/users/journey", 200, token=token)["StageId"] == stage1
    expect("PUT", "/api/users/learning-stage", 404, {"StageId": 999999}, token)

    saved = expect("PUT", "/api/users/learning-stage", 200,
                   {"StageId": stage1}, token)
    assert saved["StageId"] == stage1
    assert expect("GET", "/api/users/learning-stage", 200, token=token)["StageId"] == stage1
    journey = expect("GET", "/api/users/journey", 200, token=token)
    assert journey["StageId"] == stage1
    assert journey["SolvedProblems"] == 0
    assert journey["CompletionPercent"] == 0
    assert len(journey["Categories"]) >= 1

    admin_login = expect("POST", "/api/auth/login", 200, {
        "Email": "ci-admin@mathworld.test",
        "Password": "CI_TEST_ADMIN_PASSWORD_12345"
    })
    admin_token = admin_login["Token"]
    from integration_learning_tracks import verify_tracks
    verify_tracks(admin_token, token, registered["Id"], stage1, stage2)

    # Real guided-flow regression against the disposable PostgreSQL API:
    # a wrong first answer must count as completed in today's challenge,
    # remain incorrect, and NOT reshuffle the remaining questions.
    stage2_seed = {
        "QuestionTextAr": "اختبار تحدي اليوم: ما نتيجة 2 + 3 ؟",
        "QuestionTextEn": "Daily challenge test: what is 2 + 3?",
        "DetailedSolutionAr": "القانون المستخدم: الجمع. 2 + 3 = 5",
        "DetailedSolutionEn": "Rule used: addition. 2 + 3 = 5",
        "StageId": stage2,
        "CategoryId": 5,
        "Points": 7,
        "Options": [
            {"LatexCode": str(value), "IsCorrect": value == 5,
             "Order": index}
            for index, value in enumerate(range(4, 8), start=1)
        ],
    }
    expect("POST", "/api/admin/problems", 201, stage2_seed, admin_token)
    expect("PUT", f"/api/admin/learners/{new_student['Id']}/subscription",
           200, {"SubscriptionType": "Premium",
                 "Reason": "CI: guided daily challenge"}, admin_token)
    guided = expect("GET", "/api/users/daily-challenge",
                    200, token=stage_token)
    assert guided["Total"] >= 1 and guided["Completed"] == 0, guided
    first_id = guided["Problems"][0]["Id"]
    first_details = expect("GET", f"/api/problems/{first_id}",
                           200, token=admin_token)
    wrong_option = next(o["Id"] for o in first_details["Options"]
                        if not o["IsCorrect"])
    first_wrong = expect("POST", "/api/problems/submit", 200, {
        "ProblemId": first_id, "SelectedOptionId": wrong_option,
        "TimeSpentSeconds": 3,
    }, stage_token)
    assert first_wrong["IsCorrect"] is False, first_wrong
    guided_after_wrong = expect("GET", "/api/users/daily-challenge",
                                200, token=stage_token)
    assert [p["Id"] for p in guided_after_wrong["Problems"]] == [
        p["Id"] for p in guided["Problems"]
    ], "Daily selection must stay fixed when the first answer is wrong"
    assert guided_after_wrong["Completed"] == 0, guided_after_wrong
    assert guided_after_wrong["Correct"] == 0, guided_after_wrong
    assert guided_after_wrong["Problems"][0]["IsAnswered"] is False
    assert guided_after_wrong["Problems"][0]["IsSolved"] is False
    remaining = [p for p in guided_after_wrong["Problems"]
                 if not p["IsAnswered"]]
    assert remaining[0]["Id"] == first_id
    correct_option = next(o["Id"] for o in first_details["Options"] if o["IsCorrect"])
    retry = expect("POST", "/api/problems/submit", 200, {
        "ProblemId": first_id, "SelectedOptionId": correct_option,
        "TimeSpentSeconds": 3,
    }, stage_token)
    assert retry["IsCorrect"] is True
    after_retry = expect("GET", "/api/users/daily-challenge", 200, token=stage_token)
    assert after_retry["Completed"] == 1 and after_retry["Correct"] == 1
    assert after_retry["Problems"][0]["IsAnswered"] is True

    create = {
        "QuestionTextAr": "ما قيمة 1 + 1 ؟",
        "QuestionTextEn": "What is 1 + 1?",
        "DetailedSolutionAr": "اثنان",
        "DetailedSolutionEn": "Two",
        "StageId": stage1,
        "CategoryId": 1,
        "Points": 10,
        "Options": [
            {"LatexCode": str(v), "IsCorrect": v == 2, "Order": v}
            for v in range(1, 5)
        ]
    }
    made = expect("POST", "/api/admin/problems", 201, create, admin_token)
    problem_id = made["Id"]

    # Daily challenge is now an upgraded-account benefit, not the Free
    # ten-question quota (Free solving remains unlimited in its two categories).
    assert call("GET", "/api/users/daily-challenge", token=token)[0] == 403
    free_badges = expect("GET", "/api/users/achievements", 200, token=token)
    assert len([b for b in free_badges["Badges"] if b["IsAvailable"]]) == 2
    assert all(not b["Earned"] for b in free_badges["Badges"][2:])
    expect("PUT", f"/api/admin/learners/{registered['Id']}/subscription", 200, {
        "SubscriptionType": "Premium",
        "Reason": "CI: verify account-upgrade benefits"
    }, admin_token)
    premium_badges = expect("GET", "/api/users/achievements", 200, token=token)
    assert all(b["IsAvailable"] for b in premium_badges["Badges"])
    # Premium can browse the stable five-question daily selection.
    challenge = expect("GET", "/api/users/daily-challenge", 200, token=token)
    assert challenge["StageId"] == stage1
    assert 1 <= challenge["Total"] <= 5
    assert challenge["Total"] == len(challenge["Problems"])
    assert challenge["Completed"] == 0
    assert challenge["DateUtc"] and len(challenge["DateUtc"]) == 10
    assert all(problem["CategoryId"] in (1, 2)
               for problem in challenge["Problems"]), challenge
    assert all(not (set(problem) &
                    {"IsCorrect", "DetailedSolutionAr", "DetailedSolutionEn",
                     "CorrectOptionId", "Options", "YoutubeSolutionUrl"})
               for problem in challenge["Problems"])
    same_day = expect("GET", "/api/users/daily-challenge", 200, token=token)
    assert same_day["Problems"] == challenge["Problems"]
    assert call("GET", "/api/users/daily-challenge")[0] == 401
    assert call("GET", "/api/users/daily-challenge", token=admin_token)[0] == 403
    # A caller may not select another stage, even a non-existent one.\n    assert call("GET", "/api/users/daily-challenge?stageId=999999", token=token)[0] == 400
    admin_problems = expect("GET", "/api/admin/problems?pageSize=100",
                            200, token=admin_token)
    item = next(p for p in admin_problems["Results"] if p["Id"] == problem_id)
    correct_id = next(option["Id"] for option in item["Options"]
                      if option["IsCorrect"])
    # A registered student with no solved problems has no earned rank.
    # Do not mistake an existing account for a ranked learner.
    unranked = expect("GET",
        f"/api/users/leaderboard?stageId={stage1}&period=all",
        200, token=token)
    assert unranked.get("MyRank") is None, unranked
    assert not any(e["IsCurrentUser"] for e in unranked["Entries"]), unranked
    # Enrollment and earned leaderboard ranking are different real facts.
    assert unranked["StageParticipants"] >= 1, unranked

    solved = expect("POST", "/api/problems/submit", 200, {
        "ProblemId": problem_id,
        "SelectedOptionId": correct_id,
        "TimeSpentSeconds": 3
    }, token)
    assert solved["IsCorrect"] is True
    after = expect("GET", "/api/users/journey", 200, token=token)
    assert after["SolvedProblems"] == 1
    assert after["AttemptedProblems"] == 1
    assert after["FirstTryCorrect"] == 1
    assert after["TotalPoints"] == 10
    assert after["Categories"][0]["SolvedProblems"] == 1
    before_switch_ranks = expect("GET",
        f"/api/users/leaderboard?stageId={stage1}&period=all",
        200, token=token)
    assert before_switch_ranks["MyRank"] is not None, before_switch_ranks
    assert before_switch_ranks["TotalLearners"] >= 1, before_switch_ranks
    assert before_switch_ranks["StageParticipants"] >= 1, before_switch_ranks
    my_rank_row = next(
        e for e in before_switch_ranks["Entries"] if e["IsCurrentUser"]
    )
    # Leaderboard now uses the same solved progress as student dashboard
    # (including legacy answers that predate immutable attempt records).
    assert my_rank_row["SolvedProblems"] == after["SolvedProblems"], (
        my_rank_row, after
    )
    assert my_rank_row["Points"] == after["TotalPoints"], (
        my_rank_row, after
    )
    prefs="/api/users/leaderboard-preferences"
    assert expect("GET",prefs,200,token=token)["ShareLeaderboardFullName"] is False
    assert call("GET",prefs)[0]==401
    assert call("PUT",prefs,{"ShareLeaderboardFullName":True},admin_token)[0]==403
    assert my_rank_row["DisplayName"]=="Learning J."
    for visible, expected_name in ((True,"Learning Journey Test Learner"),(False,"Learning J.")):
        assert expect("PUT",prefs,200,{"ShareLeaderboardFullName":visible},token)["ShareLeaderboardFullName"] is visible
        rows=expect("GET",f"/api/users/leaderboard?stageId={stage1}&period=all",200,token=token)["Entries"]
        entry=next(e for e in rows if e["IsCurrentUser"])
        assert entry["DisplayName"]==expected_name, entry
        assert "Email" not in entry and "FullName" not in entry
    # A newly solved question must appear in all three leaderboard periods,
    # even when this is the only active learner in the stage.
    for period in ("weekly", "monthly"):
        recent = expect("GET",
            f"/api/users/leaderboard?stageId={stage1}&period={period}",
            200, token=token)
        mine = [row for row in recent["Entries"] if row["IsCurrentUser"]]
        assert len(mine) == 1, (period, recent)
        assert recent["MyRank"] == mine[0]["Rank"], (period, recent)
        assert mine[0]["SolvedProblems"] == 1, (period, recent)
        assert mine[0]["Points"] == after["TotalPoints"], (period, recent)
    # The administrator must see the same real learner among stage solvers.
    admin_stage = expect("GET",
        f"/api/admin/engagement/stages/{stage1}?days=30",
        200, token=admin_token)
    assert any(row["FullName"] == "Learning Journey Test Learner" and
               row["Solved"] == 1 for row in admin_stage["TopStudents"]), admin_stage
    assert any(row["TotalSolved"] >= 1 for row in admin_stage["Categories"]), admin_stage

    # One real learner must be visible even if nobody else has solved in
    # this stage. Training retries cannot count the same solved problem twice.
    assert sum(e["IsCurrentUser"] for e in before_switch_ranks["Entries"]) == 1
    assert before_switch_ranks["MyRank"] == my_rank_row["Rank"]
    # Solved questions cannot be retried individually. A learner must reset
    # the whole topic or educational stage to begin another practice cycle.
    assert call("POST", "/api/problems/submit", {
        "ProblemId": problem_id,
        "SelectedOptionId": correct_id,
        "TimeSpentSeconds": 2
    }, token)[0] == 409
    rank_after_retry = expect("GET",
        f"/api/users/leaderboard?stageId={stage1}&period=all",
        200, token=token)
    assert rank_after_retry["MyRank"] == before_switch_ranks["MyRank"]
    assert rank_after_retry["TotalLearners"] == before_switch_ranks["TotalLearners"]
    retry_row = next(e for e in rank_after_retry["Entries"] if e["IsCurrentUser"])
    assert retry_row["SolvedProblems"] == my_rank_row["SolvedProblems"]
    assert retry_row["Points"] == my_rank_row["Points"]
    unchanged = expect("GET", "/api/users/journey", 200, token=token)
    assert unchanged["SolvedProblems"] == after["SolvedProblems"]
    assert unchanged["TotalPoints"] == after["TotalPoints"]

    updated_challenge = expect("GET", "/api/users/daily-challenge", 200, token=token)
    assert [p["Id"] for p in updated_challenge["Problems"]] == [
        p["Id"] for p in challenge["Problems"]
    ], "Same UTC day must keep the same suggested questions after an answer"
    if problem_id in {p["Id"] for p in challenge["Problems"]}:
        assert updated_challenge["Completed"] == challenge["Completed"] + 1
        assert next(p for p in updated_challenge["Problems"]
                    if p["Id"] == problem_id)["IsSolved"]

    switched = expect("PUT", "/api/users/learning-stage", 200,
                      {"StageId": stage2}, token)
    assert switched["StageId"] == stage2
    other = expect("GET", "/api/users/journey", 200, token=token)
    assert other["StageId"] == stage2
    assert other["SolvedProblems"] == 0
    # A different selected stage has no earned attempts yet. Do not display a
    # fake rank for simply having a registered account.
    stage2_ranks = expect("GET",
        f"/api/users/leaderboard?stageId={stage2}&period=all",
        200, token=token)
    # JSON omit-null serializer may omit MyRank entirely when unranked.
    assert stage2_ranks.get("MyRank") is None, stage2_ranks
    assert stage2_ranks["StageParticipants"] >= 1, stage2_ranks
    assert all(not e["IsCurrentUser"] for e in stage2_ranks["Entries"]), stage2_ranks
    # A user must not query an arbitrary stage as an access workaround.
    assert call("GET",
        f"/api/users/leaderboard?stageId={stage1}&period=all",
        token=token)[0] == 403

    old = expect("GET", "/api/users/journey?stageId=" + str(stage1),
                 200, token=token)
    assert old["SolvedProblems"] == 1 and old["TotalPoints"] == 10
    profile = expect("GET", "/api/users/profile", 200, token=token)
    assert profile["CurrentStageId"] == stage2
    dashboard = expect("GET", "/api/users/dashboard", 200, token=token)
    assert dashboard["CurrentStageId"] == stage2
    assert dashboard["SolvedProblemsCount"] == 0, dashboard
    assert dashboard["TotalPoints"] == 0, dashboard
    assert dashboard["RecentSolved"] == [], dashboard
    assert expect("GET", "/api/users/solved", 200, token=token) == []
    assert expect("GET", "/api/users/favorites", 200, token=token) == []
    assert expect("GET", "/api/users/error-notebook", 200, token=token) == []

    # The original stage's records must reappear unchanged after switching back.
    expect("PUT", "/api/users/learning-stage", 200, {"StageId": stage1}, token)
    returned = expect("GET", "/api/users/dashboard", 200, token=token)
    assert returned["SolvedProblemsCount"] == 1, returned
    assert returned["TotalPoints"] == 10, returned
    assert len(returned["RecentSolved"]) == 1, returned
    solved_previews = expect("GET", "/api/users/solved", 200, token=token)
    assert len(solved_previews) == 1
    # A solved list must never label its own entries as New in either client.
    assert solved_previews[0]["IsSolved"] is True, solved_previews
    assert solved_previews[0]["HasAttempted"] is True, solved_previews
    # Switching back must restore the same scored ranking, not silently lose
    # the point record while the learner's stage selection was different.
    back_ranks = expect("GET",
        f"/api/users/leaderboard?stageId={stage1}&period=all",
        200, token=token)
    assert back_ranks["MyRank"] == before_switch_ranks["MyRank"], (
        back_ranks, before_switch_ranks
    )
    assert back_ranks["TotalLearners"] >= 1 and back_ranks["Entries"], back_ranks

    # Leave the account in stage2 to ensure persistence on next login.
    expect("PUT", "/api/users/learning-stage", 200, {"StageId": stage2}, token)

    logged_in = expect("POST", "/api/auth/login", 200, {
        "Email": "journey-learner@mathworld.test",
        "Password": "CI_TEST_PASSWORD_2026"
    })
    assert logged_in["CurrentStageId"] == stage2

    # Admin overview must treat the first *successful* solve as one success
    # even when the student's official first answer was wrong. Further
    # correct training retries must not inflate the solved count.
    def successful_stage_solves():
        overview = expect("GET", "/api/admin/engagement/overview?days=7",
                          200, token=admin_token)
        return next(item["SuccessfulSolves"] for item in overview["Stages"]
                    if item["StageId"] == stage2)

    baseline_successful = successful_stage_solves()
    retry_question = dict(create)
    retry_question.update({
        "StageId": stage2,
        "CategoryId": 5,
        "QuestionTextAr": "ما نتيجة 3 - 1 ؟",
        "QuestionTextEn": "What is 3 - 1?"
    })
    retry_problem = expect("POST", "/api/admin/problems", 201,
                           retry_question, admin_token)
    retry_id = retry_problem["Id"]
    retry_details = expect("GET", f"/api/problems/{retry_id}", 200,
                           token=admin_token)
    correct_retry = next(option["Id"] for option in retry_details["Options"]
                         if option["IsCorrect"])
    incorrect_retry = next(option["Id"] for option in retry_details["Options"]
                           if not option["IsCorrect"])
    wrong_first = expect("POST", "/api/problems/submit", 200, {
        "ProblemId": retry_id, "SelectedOptionId": incorrect_retry,
        "TimeSpentSeconds": 3,
    }, token)
    assert not wrong_first["IsCorrect"], wrong_first
    assert successful_stage_solves() == baseline_successful
    right_retry = expect("POST", "/api/problems/submit", 200, {
        "ProblemId": retry_id, "SelectedOptionId": correct_retry,
        "TimeSpentSeconds": 3,
    }, token)
    assert right_retry["IsCorrect"] and right_retry["IsSolved"], right_retry
    assert not right_retry["IsOfficialAttempt"], right_retry
    assert successful_stage_solves() == baseline_successful + 1
    assert call("POST", "/api/problems/submit", {
        "ProblemId": retry_id, "SelectedOptionId": correct_retry,
        "TimeSpentSeconds": 2,
    }, token)[0] == 409
    assert successful_stage_solves() == baseline_successful + 1

    assert call("GET", "/api/users/learning-stage")[0] == 401
    assert call("GET", "/api/users/journey")[0] == 401
    from integration_learning_sessions import verify_sessions
    verify_sessions(admin_token, token, stage_token, stage2)
    from integration_learning_certificates import verify_certificates
    verify_certificates(admin_token, token, stage_token, stage2)
    from integration_custom_exams import verify_custom_exams
    verify_custom_exams(admin_token, token, stage_token, stage2)
    # Dynamic release policies: anonymous read, admin-only writes, platform
    # independence, safe defaults, confirmation, optimistic concurrency and rollback.
    release="/api/mobile/release/android?build="
    admin_release="/api/admin/mobile/releases/android"
    assert expect("GET",release+"1",200)["Action"]=="none"
    expect("GET",release+"0",400)
    expect("GET",admin_release,401)
    expect("GET",admin_release,403,token=token)
    initial=expect("GET",admin_release,200,token=admin_token)
    assert initial["Revision"]==0 and not initial["Policy"]["Enabled"]
    policy=dict(initial["Policy"],Enabled=True,LatestVersion="1.4.0",LatestBuild=5,MinimumBuild=3,
        StoreUrl="https://play.google.com/store/apps/details?id=com.example.fixture",
        NotesAr="تحديث تجريبي",NotesEn="Test update",StoreConfirmed=False)
    payload={"Revision":0,"Policy":policy}
    expect("PUT",admin_release,403,payload,token)
    expect("PUT",admin_release,400,payload,admin_token)
    policy["StoreConfirmed"]=True
    expect("PUT",admin_release,400,{"Revision":0,"Policy":dict(policy,StoreUrl="https://example.com/app")},admin_token)
    expect("PUT",admin_release,400,{"Revision":0,"Policy":dict(policy,MinimumBuild=6)},admin_token)
    assert expect("PUT",admin_release,200,payload,admin_token)["Revision"]==1
    assert expect("GET",release+"2",200)["Action"]=="required"
    assert expect("GET",release+"3",200)["Action"]=="optional"
    assert expect("GET",release+"5",200)["Action"]=="none"
    assert expect("GET",release+"6",200)["Action"]=="none"
    assert expect("GET","/api/mobile/release/ios?build=1",200)["Action"]=="none"
    expect("PUT",admin_release,409,payload,admin_token)
    assert expect("PUT",admin_release,200,{"Revision":1,"Policy":dict(policy,Enabled=False)},admin_token)["Revision"]==2
    assert expect("GET",release+"1",200)["Action"]=="none"
    assert [r["Revision"] for r in expect("GET",admin_release,200,token=admin_token)["History"]]==[2,1,0]
    print("PASS: mobile release policy access, independent platforms, build comparisons, emergency disable and history")
    print("PASS: onboarding, invalid stage, progress and points, stage switching, old history, auth")


if __name__ == "__main__":
    main()
