namespace Payroll.Domain;

public enum PayFrequency { SemiMonthly }
public enum PayrollState { Draft, ForReview, Approved, Released, Corrected, Voided }
public enum RuleAgency { Sss, PhilHealth, PagIbig, Bir }

public sealed record AttendanceInput(int WorkingDays, int PaidDays)
{
    public void Validate()
    {
        if (WorkingDays <= 0 || PaidDays < 0 || PaidDays > WorkingDays)
            throw new ArgumentOutOfRangeException(nameof(PaidDays), "Attendance must be within the cutoff working-day range.");
    }
}

public sealed record PayrollInput(Guid EmployeeId, decimal MonthlySalary, AttendanceInput FirstCutoff, AttendanceInput SecondCutoff, DateOnly PayDate)
{
    public decimal BasicPay(AttendanceInput attendance)
    {
        attendance.Validate();
        if (MonthlySalary < 0) throw new ArgumentOutOfRangeException(nameof(MonthlySalary));
        return decimal.Round(MonthlySalary * attendance.PaidDays / attendance.WorkingDays, 2, MidpointRounding.ToEven);
    }
}

public sealed record RuleBand(decimal Minimum, decimal Maximum, decimal EmployeeRate, decimal EmployerRate, bool NeedsVerification = true, decimal EmployeeFixed = 0m);
public sealed record EffectiveRuleSet(RuleAgency Agency, string Version, DateOnly EffectiveFrom, DateOnly? EffectiveTo, string SourceUrl, DateOnly VerifiedOn, bool NeedsVerification, IReadOnlyList<RuleBand> Bands)
{
    public bool Applies(DateOnly date) => date >= EffectiveFrom && (EffectiveTo is null || date <= EffectiveTo);
}

public sealed record PayrollComponent(string Name, decimal Base, decimal EmployeeAmount, decimal EmployerAmount, string Formula, string RuleVersion, bool NeedsVerification);
public sealed record PayrollResult(decimal GrossPay, decimal EmployeeContributions, decimal WithholdingTax, decimal NetPay, decimal EmployerContributions, IReadOnlyList<PayrollComponent> Components, bool RequiresManualReview);

public sealed record ApprovedPayrollSnapshot(Guid Id, Guid EmployeeId, DateOnly PayDate, decimal MonthlySalary, int WorkingDays, int PaidDays, string RuleVersionsJson, string TraceJson, decimal GrossPay, decimal EmployeeDeductions, decimal EmployerContributions, decimal NetPay, string ApprovedBy, DateTimeOffset ApprovedAt, Guid? CorrectsSnapshotId = null);

public static class PayslipAccessPolicy
{
    public static bool CanView(string? requestingUserId, bool isOwner, string? employeeUserId, bool isReleased) =>
        isReleased && (isOwner || (!string.IsNullOrWhiteSpace(requestingUserId) && requestingUserId == employeeUserId));
}

public sealed class PayrollWorkflow
{
    public PayrollState State { get; private set; } = PayrollState.Draft;
    public ApprovedPayrollSnapshot? Snapshot { get; private set; }

    public void SubmitForReview() => Transition(PayrollState.Draft, PayrollState.ForReview);
    public void Approve(ApprovedPayrollSnapshot snapshot)
    {
        if (State != PayrollState.ForReview) throw new InvalidOperationException("Only a run under review can be approved.");
        if (Snapshot is not null) throw new InvalidOperationException("An approved snapshot is immutable.");
        Snapshot = snapshot;
        State = PayrollState.Approved;
    }
    public void Release() => Transition(PayrollState.Approved, PayrollState.Released);
    public PayrollWorkflow Correct(ApprovedPayrollSnapshot correction)
    {
        if (State is not (PayrollState.Approved or PayrollState.Released) || Snapshot is null)
            throw new InvalidOperationException("Only approved or released payroll can be corrected.");
        var next = new PayrollWorkflow();
        next.SubmitForReview();
        next.Approve(correction with { CorrectsSnapshotId = Snapshot.Id });
        next.State = PayrollState.Corrected;
        return next;
    }
    public void Void()
    {
        if (State is not (PayrollState.Approved or PayrollState.Released)) throw new InvalidOperationException("Only approved or released payroll can be voided.");
        State = PayrollState.Voided;
    }
    private void Transition(PayrollState expected, PayrollState next)
    {
        if (State != expected) throw new InvalidOperationException($"Cannot transition from {State} to {next}.");
        State = next;
    }
}

public interface IContributionCalculator
{
    RuleAgency Agency { get; }
    PayrollComponent Calculate(decimal baseAmount, EffectiveRuleSet rule);
}

public interface IWithholdingCalculator
{
    PayrollComponent Calculate(decimal taxableCompensation, EffectiveRuleSet rule);
}

public sealed class ScheduleContributionCalculator(RuleAgency agency) : IContributionCalculator
{
    public RuleAgency Agency => agency;
    public PayrollComponent Calculate(decimal baseAmount, EffectiveRuleSet rule)
    {
        if (rule.Agency != agency || rule.NeedsVerification) throw new InvalidOperationException("Rule schedule requires verification before payroll approval.");
        var band = rule.Bands.SingleOrDefault(x => baseAmount >= x.Minimum && baseAmount <= x.Maximum)
            ?? throw new InvalidOperationException($"No {agency} rule band applies.");
        if (band.NeedsVerification) throw new InvalidOperationException("Rule band requires verification before payroll approval.");
        return new(agency.ToString(), baseAmount, decimal.Round(band.EmployeeFixed + baseAmount * band.EmployeeRate, 2, MidpointRounding.ToEven), decimal.Round(baseAmount * band.EmployerRate, 2, MidpointRounding.ToEven), $"{band.EmployeeFixed} + {baseAmount} × configured schedule", rule.Version, false);
    }
}

public sealed class ScheduleWithholdingCalculator : IWithholdingCalculator
{
    public PayrollComponent Calculate(decimal taxableCompensation, EffectiveRuleSet rule)
    {
        if (rule.Agency != RuleAgency.Bir || rule.NeedsVerification) throw new InvalidOperationException("BIR schedule requires verification before payroll approval.");
        var band = rule.Bands.SingleOrDefault(x => taxableCompensation >= x.Minimum && taxableCompensation <= x.Maximum)
            ?? throw new InvalidOperationException("No BIR withholding band applies.");
        if (band.NeedsVerification) throw new InvalidOperationException("BIR bracket requires verification before payroll approval.");
        var tax = band.EmployeeFixed + Math.Max(0m, taxableCompensation - band.Minimum) * band.EmployeeRate;
        return new("BIR withholding", taxableCompensation, decimal.Round(tax, 2, MidpointRounding.ToEven), 0, $"{band.EmployeeFixed} + ({taxableCompensation} − {band.Minimum}) × {band.EmployeeRate}", rule.Version, false);
    }
}

public sealed class PayrollCalculator(IEnumerable<IContributionCalculator> contributionCalculators, IWithholdingCalculator withholdingCalculator)
{
    public PayrollResult Calculate(decimal grossPay, decimal sssBase, decimal philHealthBase, decimal pagIbigBase, decimal taxableBase, IReadOnlyDictionary<RuleAgency, EffectiveRuleSet> rules)
    {
        var components = contributionCalculators.Select(c => c.Calculate(c.Agency switch
        {
            RuleAgency.Sss => sssBase,
            RuleAgency.PhilHealth => philHealthBase,
            RuleAgency.PagIbig => pagIbigBase,
            _ => throw new InvalidOperationException("Unsupported contribution calculator.")
        }, rules[c.Agency])).ToList();
        components.Add(withholdingCalculator.Calculate(taxableBase, rules[RuleAgency.Bir]));
        var employeeContributions = components.Where(x => x.Name != "BIR withholding").Sum(x => x.EmployeeAmount);
        var withholding = components.Single(x => x.Name == "BIR withholding").EmployeeAmount;
        var employer = components.Sum(x => x.EmployerAmount);
        return new(grossPay, employeeContributions, withholding, grossPay - employeeContributions - withholding, employer, components, components.Any(x => x.NeedsVerification));
    }
}
