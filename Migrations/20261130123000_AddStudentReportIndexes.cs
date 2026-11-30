using MathWorldAPI.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MathWorldAPI.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261130123000_AddStudentReportIndexes")]
public sealed class AddStudentReportIndexes : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.CreateIndex("IX_UserProgresses_NotebookScopeReview", "UserProgresses",
            new[] { "UserId", "PracticeScopeId", "IsErrorNotebookArchived", "NextReviewAt", "ProblemId" },
            filter: "\"IsInErrorNotebook\"");
        m.CreateIndex("IX_ProblemAttempts_UserScopeSubmitted", "ProblemAttempts",
            new[] { "UserId", "PracticeScopeId", "SubmittedAt" });
        m.CreateIndex("IX_LearningSessions_UserTrackId", "LearningSessions",
            new[] { "UserId", "TrackId", "Id" });
        m.CreateIndex("IX_LearningSessionAttempts_SessionProblemSubmitted", "LearningSessionAttempts",
            new[] { "SessionId", "ProblemId", "SubmittedAtUtc" });
    }

    protected override void Down(MigrationBuilder m)
    {
        m.DropIndex("IX_UserProgresses_NotebookScopeReview", "UserProgresses");
        m.DropIndex("IX_ProblemAttempts_UserScopeSubmitted", "ProblemAttempts");
        m.DropIndex("IX_LearningSessions_UserTrackId", "LearningSessions");
        m.DropIndex("IX_LearningSessionAttempts_SessionProblemSubmitted", "LearningSessionAttempts");
    }
}
