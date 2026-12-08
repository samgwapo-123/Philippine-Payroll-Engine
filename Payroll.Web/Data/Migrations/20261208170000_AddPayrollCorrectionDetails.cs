using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Payroll.Web.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261208170000_AddPayrollCorrectionDetails")]
public partial class AddPayrollCorrectionDetails : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "CorrectionPaidDays",
            table: "PayrollEntries",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CorrectionReason",
            table: "PayrollEntries",
            type: "text",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "CorrectionPaidDays", table: "PayrollEntries");
        migrationBuilder.DropColumn(name: "CorrectionReason", table: "PayrollEntries");
    }
}
