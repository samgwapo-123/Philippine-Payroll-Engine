using System.ComponentModel.DataAnnotations;
using Payroll.Domain;

namespace Payroll.Web.Models;

public sealed class Employee
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EmployeeNumber { get; set; } = "";
    public string GivenName { get; set; } = "";
    public string FamilyName { get; set; } = "";
    public string? ApplicationUserId { get; set; }
    public ApplicationUser? ApplicationUser { get; set; }
    public DateOnly EmploymentStart { get; set; }
    public DateOnly? EmploymentEnd { get; set; }
    public decimal MonthlySalary { get; set; }
    public string GovernmentIdMasked { get; set; } = "";
    public bool Active { get; set; } = true;
}

public sealed class PayPeriod
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateOnly PayDate { get; set; }
    public int CutoffNumber { get; set; }
    public int WorkingDays { get; set; }
    public PayrollState State { get; set; } = PayrollState.Draft;
    public ICollection<AttendanceRecord> Attendance { get; set; } = new List<AttendanceRecord>();
    public ICollection<PayrollEntry> Entries { get; set; } = new List<PayrollEntry>();
}

public sealed class AttendanceRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public Guid PayPeriodId { get; set; }
    public PayPeriod PayPeriod { get; set; } = null!;
    public int PaidDays { get; set; }
    public string? OverrideReason { get; set; }
    public string EnteredBy { get; set; } = "";
    public DateTimeOffset EnteredAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class PayrollEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public Guid PayPeriodId { get; set; }
    public PayPeriod PayPeriod { get; set; } = null!;
    public PayrollState State { get; set; } = PayrollState.Draft;
    public string? SnapshotJson { get; set; }
    public decimal GrossPay { get; set; }
    public decimal EmployeeDeductions { get; set; }
    public decimal EmployerContributions { get; set; }
    public decimal WithholdingTax { get; set; }
    public decimal NetPay { get; set; }
    public Guid? CorrectsEntryId { get; set; }
    public PayrollEntry? CorrectsEntry { get; set; }
    public int? CorrectionPaidDays { get; set; }
    public string? CorrectionReason { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ReleasedAt { get; set; }
}

public sealed class StatutoryRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public RuleAgency Agency { get; set; }
    public string Version { get; set; } = "";
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string SourceUrl { get; set; } = "";
    public DateOnly? SourcePublishedOn { get; set; }
    public string Applicability { get; set; } = "";
    public DateOnly? VerifiedOn { get; set; }
    public string? VerifiedBy { get; set; }
    public bool NeedsVerification { get; set; } = true;
    public bool DemoOnly { get; set; }
    public decimal? ContributionFloor { get; set; }
    public decimal? ContributionCeiling { get; set; }
    public string BandsJson { get; set; } = "[]";
}

public sealed class AuditLog
{
    public long Id { get; set; }
    public string ActorUserId { get; set; } = "";
    public string EntityType { get; set; } = "";
    public string EntityId { get; set; } = "";
    public string Action { get; set; } = "";
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class PayrollApproval
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PayPeriodId { get; set; }
    public string ApproverUserId { get; set; } = "";
    public DateTimeOffset ApprovedAt { get; set; } = DateTimeOffset.UtcNow;
    public string Decision { get; set; } = "Approved";
    [MaxLength(500)] public string? Reason { get; set; }
}
