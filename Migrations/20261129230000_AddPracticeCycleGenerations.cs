using MathWorldAPI.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MathWorldAPI.Migrations;
[DbContext(typeof(AppDbContext))]
[Migration("20261129230000_AddPracticeCycleGenerations")]
public sealed class AddPracticeCycleGenerations : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.CreateTable("PracticeCycleGenerations",table=>new
        {
            UserId=table.Column<int>(type:"integer",nullable:false),
            StageId=table.Column<int>(type:"integer",nullable:false),
            PracticeScopeId=table.Column<int>(type:"integer",nullable:false),
            CategoryId=table.Column<int>(type:"integer",nullable:false),
            Generation=table.Column<Guid>(type:"uuid",nullable:false)
        },constraints:table=>
        {
            table.PrimaryKey("PK_PracticeCycleGenerations",x=>new{x.UserId,x.StageId,x.PracticeScopeId,x.CategoryId});
            table.ForeignKey("FK_PracticeCycleGenerations_Users_UserId",x=>x.UserId,"Users","Id",onDelete:ReferentialAction.Cascade);
        });
        m.Sql("ALTER TABLE \"PracticeCycleGenerations\" ENABLE ROW LEVEL SECURITY; REVOKE ALL ON TABLE \"PracticeCycleGenerations\" FROM PUBLIC;");
        m.Sql("DO $$ BEGIN IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'anon') THEN REVOKE ALL ON TABLE \"PracticeCycleGenerations\" FROM anon; END IF; IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'authenticated') THEN REVOKE ALL ON TABLE \"PracticeCycleGenerations\" FROM authenticated; END IF; END $$;");
    }
    protected override void Down(MigrationBuilder m)=>throw new NotSupportedException("Practice cycle generations cannot be discarded safely.");
}
