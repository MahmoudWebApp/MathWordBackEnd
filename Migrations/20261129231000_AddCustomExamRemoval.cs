using MathWorldAPI.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MathWorldAPI.Migrations;
[DbContext(typeof(AppDbContext))]
[Migration("20261129231000_AddCustomExamRemoval")]
public sealed class AddCustomExamRemoval : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
        => migrationBuilder.AddColumn<DateTime>(name:"DeletedAtUtc",table:"CustomExams",type:"timestamp with time zone",nullable:true);

    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropColumn(name:"DeletedAtUtc",table:"CustomExams");
}
