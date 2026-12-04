using MathWorldAPI.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MathWorldAPI.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261204100000_ScopeActiveCustomExamsByGrade")]
public sealed class ScopeActiveCustomExamsByGrade : Migration
{
    private const string Active = "\"FinishedAtUtc\" IS NULL AND \"AbandonedAtUtc\" IS NULL";

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_CustomExams_UserId_StageId_TrackId",
            table: "CustomExams", columns: new[] { "UserId", "StageId", "TrackId" },
            unique: true, filter: Active);
        migrationBuilder.DropIndex(name: "IX_CustomExams_UserId", table: "CustomExams");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // If a learner has open exams in multiple grades, rollback must fail
        // rather than silently abandon or delete a learner's progress.
        migrationBuilder.CreateIndex(name: "IX_CustomExams_UserId", table: "CustomExams",
            column: "UserId", unique: true, filter: Active);
        migrationBuilder.DropIndex(name: "IX_CustomExams_UserId_StageId_TrackId", table: "CustomExams");
    }
}
