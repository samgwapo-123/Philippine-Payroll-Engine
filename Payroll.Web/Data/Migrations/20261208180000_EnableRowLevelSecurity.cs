using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Payroll.Web.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261208180000_EnableRowLevelSecurity")]
public sealed partial class EnableRowLevelSecurity : Migration
{
    private static readonly string[] Tables =
    [
        "AspNetRoles",
        "AspNetRoleClaims",
        "AspNetUsers",
        "AspNetUserClaims",
        "AspNetUserLogins",
        "AspNetUserRoles",
        "AspNetUserTokens",
        "Employees",
        "PayPeriods",
        "AttendanceRecords",
        "PayrollEntries",
        "StatutoryRules",
        "AuditLogs",
        "PayrollApprovals"
    ];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var table in Tables)
            migrationBuilder.Sql($"ALTER TABLE public.\"{table}\" ENABLE ROW LEVEL SECURITY;");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var table in Tables)
            migrationBuilder.Sql($"ALTER TABLE public.\"{table}\" DISABLE ROW LEVEL SECURITY;");
    }
}
