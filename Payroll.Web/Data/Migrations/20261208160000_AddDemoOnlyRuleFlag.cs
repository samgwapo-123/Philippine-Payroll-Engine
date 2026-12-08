using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Payroll.Web.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261208160000_AddDemoOnlyRuleFlag")]
public partial class AddDemoOnlyRuleFlag : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<bool>(
            name: "DemoOnly",
            table: "StatutoryRules",
            type: "boolean",
            nullable: false,
            defaultValue: false);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(name: "DemoOnly", table: "StatutoryRules");
}
