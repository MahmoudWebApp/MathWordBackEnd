using MathWorldAPI.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MathWorldAPI.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20270101120000_UpdatePremiumAnnualPrice")]
public sealed class UpdatePremiumAnnualPrice : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => UpdateConstraint(migrationBuilder, "10.00");
    protected override void Down(MigrationBuilder migrationBuilder) => UpdateConstraint(migrationBuilder, "5.00");

    private static void UpdateConstraint(MigrationBuilder migrationBuilder, string limit)
    {
        migrationBuilder.DropCheckConstraint("CK_PremiumDiscountCodes_Amount", "PremiumDiscountCodes");
        migrationBuilder.AddCheckConstraint("CK_PremiumDiscountCodes_Amount", "PremiumDiscountCodes", $"\"Amount\" >= 0 AND ((\"DiscountKind\" = 'Percentage' AND \"Amount\" <= 100) OR (\"DiscountKind\" = 'FixedUsd' AND \"Amount\" <= {limit}))");
    }
}
