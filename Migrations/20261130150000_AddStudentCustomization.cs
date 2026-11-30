using MathWorldAPI.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MathWorldAPI.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261130150000_AddStudentCustomization")]
public sealed class AddStudentCustomization : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.AddColumn<string>("AvatarKey", "Users", type: "character varying(24)", maxLength: 24, nullable: true);
        m.AddColumn<string>("DisplayName", "Users", type: "character varying(60)", maxLength: 60, nullable: true);
    }
    protected override void Down(MigrationBuilder m)
    {
        m.DropColumn("AvatarKey", "Users");
        m.DropColumn("DisplayName", "Users");
    }
}
