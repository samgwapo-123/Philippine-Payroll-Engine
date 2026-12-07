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

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnforceHistoryIntegrity();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnforceHistoryIntegrity();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void EnforceHistoryIntegrity()
    {
        foreach (var entry in ChangeTracker.Entries<PayrollEntry>())
        {
            if (entry.State == EntityState.Deleted && entry.Entity.State is Payroll.Domain.PayrollState.Approved or Payroll.Domain.PayrollState.Released or Payroll.Domain.PayrollState.Corrected or Payroll.Domain.PayrollState.Voided)
                throw new InvalidOperationException("Approved payroll history cannot be deleted.");
            if (entry.State != EntityState.Modified || entry.OriginalValues.GetValue<Payroll.Domain.PayrollState>(nameof(PayrollEntry.State)) is not (Payroll.Domain.PayrollState.Approved or Payroll.Domain.PayrollState.Released or Payroll.Domain.PayrollState.Corrected or Payroll.Domain.PayrollState.Voided)) continue;
            var immutable = new[] { nameof(PayrollEntry.EmployeeId), nameof(PayrollEntry.PayPeriodId), nameof(PayrollEntry.SnapshotJson), nameof(PayrollEntry.GrossPay), nameof(PayrollEntry.EmployeeDeductions), nameof(PayrollEntry.EmployerContributions), nameof(PayrollEntry.WithholdingTax), nameof(PayrollEntry.NetPay), nameof(PayrollEntry.CorrectsEntryId), nameof(PayrollEntry.ApprovedAt), nameof(PayrollEntry.ApprovedBy) };
            if (immutable.Any(name => entry.Property(name).IsModified)) throw new InvalidOperationException("Approved payroll values and snapshots are immutable; create a linked correction.");
        }
        if (ChangeTracker.Entries<AuditLog>().Any(x => x.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Audit history is append-only.");
    }
}
