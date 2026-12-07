using Payroll.Domain;

namespace Payroll.Tests;

public sealed class PayrollDomainTests
{
    [Fact]
    public void BasicPayProratesAgainstCutoffWorkingDays()
    {
        var input = new PayrollInput(Guid.NewGuid(), 1000m, new(10, 8), new(10, 10), DateOnly.FromDateTime(DateTime.Today));
        Assert.Equal(800m, input.BasicPay(input.FirstCutoff));
        Assert.Equal(1000m, input.BasicPay(input.SecondCutoff));
    }

    [Fact]
    public void UnverifiedRulesCannotBeUsedForCalculations()
    {
        var rule = new EffectiveRuleSet(RuleAgency.Sss, "sample", DateOnly.MinValue, null, "", DateOnly.MinValue, true,
            [new RuleBand(0, decimal.MaxValue, 0.05m, 0.10m)]);
        var calculator = new ScheduleContributionCalculator(RuleAgency.Sss);
        Assert.Throws<InvalidOperationException>(() => calculator.Calculate(100m, rule));
    }

    [Fact]
    public void AttendanceRejectsInvalidCounts()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AttendanceInput(0, 0).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() => new AttendanceInput(10, 11).Validate());
    }

    [Fact]
    public void PayrollMustBeReviewedBeforeApprovalAndReleasedAfterApproval()
    {
        var workflow = new PayrollWorkflow();
        Assert.Throws<InvalidOperationException>(() => workflow.Release());
        workflow.SubmitForReview();
        workflow.Approve(new(Guid.NewGuid(), Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), 0, 0, 0, "{}", "{}", 0, 0, 0, 0, "owner", DateTimeOffset.UtcNow));
        workflow.Release();
        Assert.Equal(PayrollState.Released, workflow.State);
    }

    [Fact]
    public void PayslipIsVisibleOnlyToItsEmployeeOrOwnerAndOnlyAfterRelease()
    {
        Assert.True(PayslipAccessPolicy.CanView("employee-a", false, "employee-a", true));
        Assert.False(PayslipAccessPolicy.CanView("employee-a", false, "employee-b", true));
        Assert.False(PayslipAccessPolicy.CanView("employee-a", false, "employee-a", false));
        Assert.True(PayslipAccessPolicy.CanView("owner-id", true, "employee-b", true));
    }
}
