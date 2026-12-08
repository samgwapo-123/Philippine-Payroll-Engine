using Payroll.Domain;

namespace Payroll.Tests;

public sealed class PayrollDomainTests
{
    [Fact]
    public void BasicPayProratesAgainstCutoffWorkingDays()
    {
        var input = new PayrollInput(Guid.NewGuid(), 30_000m, new(10, 8), new(10, 10), DateOnly.FromDateTime(DateTime.Today));
        Assert.Equal(12_000m, input.BasicPay(input.FirstCutoff));
        Assert.Equal(15_000m, input.BasicPay(input.SecondCutoff));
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
    public void Verified2025SemiMonthlyWorkedExampleMatchesSourceTables()
    {
        var rules = RulesEffectiveOn(new DateOnly(2025, 6, 30));
        var calculator = CreatePayrollCalculator();

        // Monthly basic salary P30,000, split over two equal working-day cutoffs.
        // SSS: MSC P30,000; employee P1,500, employer P3,000 + P30 EC.
        // PhilHealth: 5% of P30,000, split P750/P750.
        // Pag-IBIG: capped fund salary P10,000; P200 employee and employer.
        // Cutoff 2 withholding base: P15,000 - P1,500 - P750 - P200 = P12,550.
        // Annex E semi-monthly tax: 15% × (P12,550 - P10,417) = P319.95.
        var result = calculator.Calculate(15_000m, 30_000m, 30_000m, 30_000m, true, rules);

        Assert.Equal(2_450m, result.EmployeeContributions);
        Assert.Equal(319.95m, result.WithholdingTax);
        Assert.Equal(12_230.05m, result.NetPay);
        Assert.Equal(3_980m, result.EmployerContributions);
        Assert.Equal(15_000m, result.GrossPay);
        Assert.False(result.RequiresManualReview);
        Assert.Collection(result.Components,
            c => { Assert.Equal("Sss", c.Name); Assert.Equal(1_500m, c.EmployeeAmount); Assert.Equal(3_030m, c.EmployerAmount); },
            c => { Assert.Equal("PhilHealth", c.Name); Assert.Equal(750m, c.EmployeeAmount); Assert.Equal(750m, c.EmployerAmount); },
            c => { Assert.Equal("PagIbig", c.Name); Assert.Equal(200m, c.EmployeeAmount); Assert.Equal(200m, c.EmployerAmount); },
            c => { Assert.Equal("BIR withholding", c.Name); Assert.Equal(319.95m, c.EmployeeAmount); });
    }

    [Fact]
    public void FirstCutoffDoesNotWithholdMonthlyContributions()
    {
        var rules = RulesEffectiveOn(new DateOnly(2025, 6, 15));
        var result = CreatePayrollCalculator().Calculate(15_000m, 30_000m, 30_000m, 30_000m, false, rules);

        Assert.Equal(0m, result.EmployeeContributions);
        Assert.Equal(0m, result.EmployerContributions);
        Assert.Equal(687.45m, result.WithholdingTax);
        Assert.Equal(14_312.55m, result.NetPay);
    }

    [Fact]
    public void VerifiedRulesCarrySourcesDatesAndApplicablePayPeriods()
    {
        var schedules = StatutoryRuleCatalog.CreateVerifiedSchedules();
        Assert.All(schedules.Where(x => !x.DemoOnly), rule =>
        {
            Assert.StartsWith("https://", rule.SourceUrl);
            Assert.False(string.IsNullOrWhiteSpace(rule.Applicability));
            Assert.False(rule.NeedsVerification);
            Assert.NotNull(rule.VerifiedOn);
            Assert.NotEmpty(rule.Bands);
        });

        var futurePhilHealth = Assert.Single(schedules, x => x.Version == "PHIC-2026-DEMO-CARRYFORWARD");
        Assert.True(futurePhilHealth.NeedsVerification);
        Assert.True(futurePhilHealth.DemoOnly);
        Assert.NotEmpty(futurePhilHealth.Bands);
        Assert.Contains("NOT OFFICIALLY VERIFIED", futurePhilHealth.Applicability);
        Assert.True(futurePhilHealth.Applies(new DateOnly(2026, 12, 8)));
        Assert.False(RulesEffectiveOn(new DateOnly(2026, 12, 8)).TryGetValue(RuleAgency.PhilHealth, out var applicable)
            && !applicable.NeedsVerification);
    }

    [Fact]
    public void PhilHealthCarryForwardRequiresExplicitDevelopmentDemoOptInAndRemainsUnverified()
    {
        var demoRule = StatutoryRuleCatalog.CreateVerifiedSchedules().Single(x => x.DemoOnly);
        var calculator = new ScheduleContributionCalculator(RuleAgency.PhilHealth);

        Assert.Throws<InvalidOperationException>(() => calculator.Calculate(30_000m, demoRule));
        var result = calculator.Calculate(30_000m, demoRule, allowDemoOnly: true);

        Assert.Equal(750m, result.EmployeeAmount);
        Assert.Equal(750m, result.EmployerAmount);
        Assert.True(result.NeedsVerification);
        Assert.Contains("DEMO-CARRYFORWARD", result.RuleVersion);
    }

    [Fact]
    public void PhilHealthAppliesTheOfficialMonthlyFloorAndCeiling()
    {
        var rule = RulesEffectiveOn(new DateOnly(2025, 1, 1))[RuleAgency.PhilHealth];
        var calculator = new ScheduleContributionCalculator(RuleAgency.PhilHealth);

        var belowFloor = calculator.Calculate(8_000m, rule);
        var aboveCeiling = calculator.Calculate(120_000m, rule);

        Assert.Equal(250m, belowFloor.EmployeeAmount);
        Assert.Equal(250m, belowFloor.EmployerAmount);
        Assert.Equal(2_500m, aboveCeiling.EmployeeAmount);
        Assert.Equal(2_500m, aboveCeiling.EmployerAmount);
    }

    [Fact]
    public void PagIbigUsesTheEmployeeThresholdAndMonthlySalaryCeiling()
    {
        var rule = RulesEffectiveOn(new DateOnly(2025, 1, 1))[RuleAgency.PagIbig];
        var calculator = new ScheduleContributionCalculator(RuleAgency.PagIbig);

        var atThreshold = calculator.Calculate(1_500m, rule);
        var aboveCeiling = calculator.Calculate(25_000m, rule);

        Assert.Equal(15m, atThreshold.EmployeeAmount);
        Assert.Equal(30m, atThreshold.EmployerAmount);
        Assert.Equal(200m, aboveCeiling.EmployeeAmount);
        Assert.Equal(200m, aboveCeiling.EmployerAmount);
    }

    [Fact]
    public void SssMapsSalaryCreditsAndAppliesEmployerOnlyEcBands()
    {
        var rule = RulesEffectiveOn(new DateOnly(2025, 1, 1))[RuleAgency.Sss];
        var calculator = new ScheduleContributionCalculator(RuleAgency.Sss);

        var lowerEcBand = calculator.Calculate(14_500m, rule);
        var higherEcBand = calculator.Calculate(15_000m, rule);
        var aboveMaximum = calculator.Calculate(50_000m, rule);

        Assert.Equal(725m, lowerEcBand.EmployeeAmount);
        Assert.Equal(1_460m, lowerEcBand.EmployerAmount);
        Assert.Equal(750m, higherEcBand.EmployeeAmount);
        Assert.Equal(1_530m, higherEcBand.EmployerAmount);
        Assert.Equal(1_750m, aboveMaximum.EmployeeAmount);
        Assert.Equal(3_530m, aboveMaximum.EmployerAmount);
    }

    public static IEnumerable<object[]> BirSemiMonthlyBracketExamples =>
    [
        [10_417m, 0m],
        [16_667m, 937.50m],
        [33_333m, 4_270.70m],
        [83_333m, 16_770.70m],
        [333_333m, 91_770.70m],
        [333_334m, 91_771.05m]
    ];

    [Theory]
    [MemberData(nameof(BirSemiMonthlyBracketExamples))]
    public void BirWithholdingMatchesEverySemiMonthlyAnnexEThreshold(decimal taxableCompensation, decimal expectedTax)
    {
        var rule = RulesEffectiveOn(new DateOnly(2025, 1, 1))[RuleAgency.Bir];

        var result = new ScheduleWithholdingCalculator().Calculate(taxableCompensation, rule);

        Assert.Equal(expectedTax, result.EmployeeAmount);
    }

    private static PayrollCalculator CreatePayrollCalculator() => new(
        [new ScheduleContributionCalculator(RuleAgency.Sss), new ScheduleContributionCalculator(RuleAgency.PhilHealth), new ScheduleContributionCalculator(RuleAgency.PagIbig)],
        new ScheduleWithholdingCalculator());

    private static Dictionary<RuleAgency, EffectiveRuleSet> RulesEffectiveOn(DateOnly date) =>
        StatutoryRuleCatalog.CreateVerifiedSchedules()
            .Where(x => x.Applies(date) && !x.NeedsVerification)
            .GroupBy(x => x.Agency)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(x => x.EffectiveFrom).First());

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
