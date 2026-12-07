using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Payroll.Web.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261208120000_AddStatutoryRuleApplicability")]
public partial class AddStatutoryRuleApplicability : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Applicability",
            table: "StatutoryRules",
            type: "text",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<decimal>(
            name: "ContributionCeiling",
            table: "StatutoryRules",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "ContributionFloor",
            table: "StatutoryRules",
            type: "numeric(18,2)",
            precision: 18,
            scale: 2,
            nullable: true);

        migrationBuilder.AddColumn<DateOnly>(
            name: "SourcePublishedOn",
            table: "StatutoryRules",
            type: "date",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Applicability", table: "StatutoryRules");
        migrationBuilder.DropColumn(name: "ContributionCeiling", table: "StatutoryRules");
        migrationBuilder.DropColumn(name: "ContributionFloor", table: "StatutoryRules");
        migrationBuilder.DropColumn(name: "SourcePublishedOn", table: "StatutoryRules");
    }
}
