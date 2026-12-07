using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Payroll.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<PayPeriod> PayPeriods => Set<PayPeriod>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<PayrollEntry> PayrollEntries => Set<PayrollEntry>();
    public DbSet<StatutoryRule> StatutoryRules => Set<StatutoryRule>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<PayrollApproval> PayrollApprovals => Set<PayrollApproval>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<Employee>().HasIndex(x => x.EmployeeNumber).IsUnique();
        builder.Entity<Employee>().HasOne(x => x.ApplicationUser).WithOne().HasForeignKey<Employee>(x => x.ApplicationUserId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<Employee>().Property(x => x.MonthlySalary).HasPrecision(18, 2);
        builder.Entity<PayPeriod>().HasIndex(x => new { x.StartDate, x.EndDate }).IsUnique();
        builder.Entity<AttendanceRecord>().HasIndex(x => new { x.EmployeeId, x.PayPeriodId }).IsUnique();
        builder.Entity<PayrollEntry>().HasIndex(x => new { x.EmployeeId, x.PayPeriodId });
        builder.Entity<PayrollEntry>().Property(x => x.GrossPay).HasPrecision(18, 2);
        builder.Entity<PayrollEntry>().Property(x => x.EmployeeDeductions).HasPrecision(18, 2);
        builder.Entity<PayrollEntry>().Property(x => x.EmployerContributions).HasPrecision(18, 2);
        builder.Entity<PayrollEntry>().Property(x => x.WithholdingTax).HasPrecision(18, 2);
        builder.Entity<PayrollEntry>().Property(x => x.NetPay).HasPrecision(18, 2);
        builder.Entity<StatutoryRule>().HasIndex(x => new { x.Agency, x.EffectiveFrom }).IsUnique();
    }
}
