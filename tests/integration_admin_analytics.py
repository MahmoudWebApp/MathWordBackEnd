#!/usr/bin/env python3
"""Admin/student segregation and stage analytics tests on disposable PostgreSQL."""
from integration_problem_history import (
    BASE, api, create_question, expect, student, submit, token_of, wait_ready,
    ADMIN_EMAIL, ADMIN_PASSWORD
)

def main():
    assert BASE.startswith(("http://127.0.0.1:", "http://localhost:")), (
        "Refusing admin integration tests against a remote environment"
    )
    wait_ready()
    admin = token_of(expect("POST", "/api/auth/login", 200, {
        "Email": ADMIN_EMAIL, "Password": ADMIN_PASSWORD
    }))
    learner = student(42)

    question_id, correct_option = create_question(admin, 42)

    # Admin retains profile, content and analytics access but cannot answer.
    expect("GET", "/api/users/profile", 200, token=admin)
    for method, path, body in [
        ("POST", "/api/problems/submit", {
            "ProblemId": question_id, "SelectedOptionId": correct_option,
            "TimeSpentSeconds": 4
        }),
        ("GET", "/api/users/dashboard", None),
        ("GET", "/api/users/favorites", None),
        ("GET", "/api/users/solved", None),
        ("GET", "/api/users/error-notebook", None),
        ("POST", "/api/users/favorite/toggle", {
            "ProblemId": question_id, "IsFavorite": True
        }),
        ("GET", f"/api/users/favorite/check/{question_id}", None),
        ("GET", "/api/users/learning-stage", None),
        ("GET", "/api/users/journey?stageId=1", None),
        ("PUT", "/api/users/learning-stage", {"StageId": 1}),
    ]:
        result, payload = api(method, path, body, admin)
        assert result == 403, (method, path, result, payload)

    # Retired student history route is absent for all roles. Admin receives
    # immutable attempts via the separate /api/admin/learners/... endpoint.
    expect("GET", f"/api/problems/{question_id}/attempts", 404, token=admin)
    expect("GET", f"/api/problems/{question_id}/attempts", 404, token=learner)

    # Authenticated students must never access the admin dashboards or PII.
    expect("GET", "/api/admin/analytics/overview", 403, token=learner)
    expect("GET", "/api/admin/analytics/stages/1", 403, token=learner)
    expect("GET", "/api/admin/users", 403, token=learner)

    overview = expect("GET", "/api/admin/analytics/overview?days=7", 200,
                      token=admin)
    assert overview["TotalStudents"] == 1, overview
    assert overview["AttemptsInWindow"] == 0, overview
    assert len(overview["DailyActivity"]) == 7, overview
    assert all(day["Attempts"] == 0 for day in overview["DailyActivity"])
    assert overview["MostMissedCategories"] == [], overview
    assert overview["MostMissedProblems"] == [], overview
    assert len(overview["Stages"]) == 4, overview
    assert sum(x["Problems"] for x in overview["Stages"]) == 1, overview

    # Admin viewing question details must not become a learner solve.
    expect("GET", f"/api/problems/{question_id}", 200, token=admin)

    question = expect("GET", f"/api/problems/{question_id}", 200, token=admin)
    wrong_option = next(option["Id"] for option in question["Options"]
                        if not option["IsCorrect"])
    wrong, wrong_result = submit(learner, question_id, wrong_option)
    assert wrong == 200, (wrong, wrong_result)
    success, payload = submit(learner, question_id, correct_option)
    assert success == 200, (success, payload)

    overview = expect("GET", "/api/admin/analytics/overview?days=7", 200,
                      token=admin)
    assert overview["TotalStudents"] == 1, overview
    assert overview["ActiveStudentsInWindow"] == 1, overview
    assert overview["AttemptsInWindow"] == 2, overview
    assert overview["CorrectAttemptsInWindow"] == 1, overview
    assert overview["TotalUniqueSolved"] == 1, overview
    assert overview["CorrectRatePercent"] == 50.0, overview
    assert len(overview["DailyActivity"]) == 7, overview
    assert sum(day["Attempts"] for day in overview["DailyActivity"]) == 2
    assert sum(day["CorrectAttempts"] for day in overview["DailyActivity"]) == 1
    assert sum(day["UniqueStudents"] for day in overview["DailyActivity"]) == 1
    assert len(overview["MostMissedCategories"]) == 1, overview
    weak = overview["MostMissedCategories"][0]
    assert weak["StageId"] == 1 and weak["CategoryId"] == 1, weak
    assert weak["IncorrectAttemptsInWindow"] == 1, weak
    assert weak["CorrectAttemptsInWindow"] == 1, weak
    assert weak["IncorrectRatePercent"] == 50.0, weak
    assert weak["AverageAttemptSeconds"] >= 0, weak
    assert len(overview["MostMissedProblems"]) == 1, overview
    most_missed = overview["MostMissedProblems"][0]
    assert most_missed["ProblemId"] == question_id
    assert most_missed["IncorrectAttemptsInWindow"] == 1
    assert most_missed["CorrectAttemptsInWindow"] == 1
    stage = next(x for x in overview["Stages"] if x["StageId"] == 1)
    assert stage["Problems"] == 1, stage
    assert stage["UniqueSolved"] == 1, stage
    assert stage["ActiveStudentsInWindow"] == 1, stage
    assert stage["AttemptsInWindow"] == 2, stage

    details = expect("GET", "/api/admin/analytics/stages/1?days=7", 200,
                     token=admin)
    assert details["Summary"]["StageId"] == 1, details
    # Restricting aggregate queries to one stage must match overview metrics.
    assert details["Summary"] == stage, details
    assert details["Categories"], details
    cat = next(x for x in details["Categories"] if x["Problems"] == 1)
    assert cat["UniqueSolved"] == 1 and cat["AttemptsInWindow"] == 2, cat
    assert details["TopLearners"][0]["UniqueSolved"] == 1, details
    assert details["TopLearners"][0]["AwardedPoints"] == 10, details
    assert len(details["DailyActivity"]) == 7, details
    assert sum(day["Attempts"] for day in details["DailyActivity"]) == 2

    scoped = expect("GET", "/api/admin/analytics/stages/1?days=7&categoryId=1", 200, token=admin)
    assert scoped["CategoryId"] == 1 and len(scoped["Categories"]) == 1
    assert scoped["Summary"]["AttemptsInWindow"] == 2
    assert scoped["Summary"]["Problems"] == 1
    assert scoped["TopLearners"][0]["AwardedPoints"] == 10
    # Scoped requests skip the all-stage aggregate; the resulting summary
    # must still contain the original stage identity and all scoped metrics.
    for key in ("StageId", "NameAr", "NameEn", "Problems", "SelectedStudents",
                "UniqueSolved", "ActiveStudentsInWindow", "AttemptsInWindow",
                "CorrectAttemptsInWindow", "CorrectRatePercent"):
        assert scoped["Summary"][key] == stage[key], (key, scoped)
    assert scoped["Summary"]["Categories"] == 1
    assert scoped["DailyActivity"] == details["DailyActivity"]
    assert scoped["TopLearners"] == details["TopLearners"]
    expect("GET", "/api/admin/analytics/stages/999?categoryId=1", 404, token=admin)
    expect("GET", "/api/admin/analytics/stages/1?categoryId=0", 400, token=admin)
    expect("GET", "/api/admin/analytics/stages/2?categoryId=1", 400, token=admin)
    expect("GET", "/api/admin/analytics/stages/1?categoryId=1", 403, token=learner)

    other = expect("GET", "/api/admin/analytics/stages/2", 200, token=admin)
    assert other["Summary"]["UniqueSolved"] == 0
    assert not other["TopLearners"]
    expect("GET", "/api/admin/analytics/stages/999", 404, token=admin)
    expect("GET", "/api/admin/analytics/overview?days=0", 400, token=admin)
    expect("GET", "/api/admin/analytics/stages/1?days=366", 400, token=admin)

    old_stats = expect("GET", "/api/admin/stats", 200, token=admin)
    assert old_stats["TotalUsers"] == 1, old_stats
    assert old_stats["TotalSolved"] == 1, old_stats
    public_stats = expect("GET", "/api/stats", 200)
    assert public_stats["TotalUsers"] == 1, public_stats
    assert public_stats["TotalSolved"] == 1, public_stats
    print("PASS: operator role cannot learn, student cannot access analytics; "
          "per-stage, category and daily metrics are correct")

if __name__ == "__main__":
    main()
