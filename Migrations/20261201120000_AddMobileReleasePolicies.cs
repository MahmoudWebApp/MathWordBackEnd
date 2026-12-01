using MathWorldAPI.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MathWorldAPI.Migrations;

// Explicit SQL ledger (not an EF tracked entity). No existing data is changed.
[DbContext(typeof(AppDbContext))]
[Migration("20261201120000_AddMobileReleasePolicies")]
public sealed class AddMobileReleasePolicies : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        CREATE TABLE public."MobileReleasePolicies" (
            "Platform" text NOT NULL CHECK ("Platform" IN ('android','ios')),
            "Revision" integer NOT NULL CHECK ("Revision" >= 0),
            "PolicyJson" jsonb NOT NULL,
            "ActorUserId" integer NOT NULL,
            "CreatedAtUtc" timestamptz NOT NULL,
            PRIMARY KEY ("Platform","Revision")
        );
        INSERT INTO public."MobileReleasePolicies" VALUES
            ('android',0,'{}',0,now()), ('ios',0,'{}',0,now());
        ALTER TABLE public."MobileReleasePolicies" ENABLE ROW LEVEL SECURITY;
        REVOKE ALL ON TABLE public."MobileReleasePolicies" FROM PUBLIC;
        DO $release_security$
        DECLARE api_role text;
        BEGIN
            FOREACH api_role IN ARRAY ARRAY['anon','authenticated']
            LOOP
                IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname=api_role) THEN
                    EXECUTE format('REVOKE ALL ON TABLE public."MobileReleasePolicies" FROM %I',api_role);
                END IF;
            END LOOP;
        END $release_security$;
        """);
    protected override void Down(MigrationBuilder m) =>
        throw new NotSupportedException("Export release history before a destructive rollback.");
}
