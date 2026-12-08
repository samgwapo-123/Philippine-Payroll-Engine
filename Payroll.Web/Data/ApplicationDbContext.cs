using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Payroll.Web.Models;

namespace Payroll.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options), IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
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
        builder.Entity<IdentityUserLogin<string>>(entity =>
        {
            entity.Property(value => value.LoginProvider).HasAnnotation("MaxLength", null).HasColumnType("text");
            entity.Property(value => value.ProviderKey).HasAnnotation("MaxLength", null).HasColumnType("text");
        });
        builder.Entity<IdentityUserToken<string>>(entity =>
        {
            entity.Property(value => value.LoginProvider).HasAnnotation("MaxLength", null).HasColumnType("text");
            entity.Property(value => value.Name).HasAnnotation("MaxLength", null).HasColumnType("text");
        });
        builder.Entity<ApplicationUser>()
            .Property(value => value.PhoneNumber)
            .HasAnnotation("MaxLength", null)
            .HasColumnType("text");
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
        builder.Entity<StatutoryRule>().Property(x => x.ContributionFloor).HasPrecision(18, 2);
        builder.Entity<StatutoryRule>().Property(x => x.ContributionCeiling).HasPrecision(18, 2);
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
            var immutable = new[] { nameof(PayrollEntry.EmployeeId), nameof(PayrollEntry.PayPeriodId), nameof(PayrollEntry.SnapshotJson), nameof(PayrollEntry.GrossPay), nameof(PayrollEntry.EmployeeDeductions), nameof(PayrollEntry.EmployerContributions), nameof(PayrollEntry.WithholdingTax), nameof(PayrollEntry.NetPay), nameof(PayrollEntry.CorrectsEntryId), nameof(PayrollEntry.CorrectionPaidDays), nameof(PayrollEntry.CorrectionReason), nameof(PayrollEntry.ApprovedAt), nameof(PayrollEntry.ApprovedBy) };
            if (immutable.Any(name => entry.Property(name).IsModified)) throw new InvalidOperationException("Approved payroll values and snapshots are immutable; create a linked correction.");
        }
        foreach (var entry in ChangeTracker.Entries<StatutoryRule>())
        {
            if (entry.State == EntityState.Deleted)
                throw new InvalidOperationException("Effective-dated statutory rule history cannot be deleted.");
            if (entry.State != EntityState.Modified)
                continue;

            var originalNeedsVerification = entry.OriginalValues.GetValue<bool>(nameof(StatutoryRule.NeedsVerification));
            var originalVersion = entry.OriginalValues.GetValue<string>(nameof(StatutoryRule.Version));
            var replacingUnusablePlaceholder = originalNeedsVerification
                && IsKnownPlaceholder(originalVersion)
                && !string.Equals(originalVersion, entry.Entity.Version, StringComparison.Ordinal);
            if (!replacingUnusablePlaceholder)
                throw new InvalidOperationException("A statutory rule version is immutable; add a new effective-dated version instead.");
        }
        if (ChangeTracker.Entries<AuditLog>().Any(x => x.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Audit history is append-only.");
    }

    private static bool IsKnownPlaceholder(string version) =>
        version.Contains("placeholder", StringComparison.OrdinalIgnoreCase)
        || version.Contains("sample", StringComparison.OrdinalIgnoreCase)
        || version.Contains("seed", StringComparison.OrdinalIgnoreCase)
        || version.Contains("pending-verification", StringComparison.OrdinalIgnoreCase);
}
