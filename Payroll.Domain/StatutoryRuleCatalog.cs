namespace Payroll.Domain;

/// <summary>
/// Source-checked rule data for the supported private-sector, monthly-paid,
/// semi-monthly basic-salary scenario. Values are kept out of calculation code.
/// </summary>
public static class StatutoryRuleCatalog
{
    public static readonly DateOnly SourceReviewDate = new(2026, 12, 8);

    public static IReadOnlyList<EffectiveRuleSet> CreateVerifiedSchedules()
    {
        var sssUrl = "https://www.sss.gov.ph/wp-content/uploads/2024/12/2025-SSS-Contribution-Table-rev.pdf";
        var philHealthUrl = "https://www.philhealth.gov.ph/advisories/2025/PA2025-0002.pdf";
        var philHealthScheduleUrl = "https://www.philhealth.gov.ph/uhc/";
        var pagIbigUrl = "https://www.pagibigfund.gov.ph/documents/Circular%20No.%20%20460%20-%20Guidelines%20on%20the%20%20Pag-IBIG%20Fund's%20Implementation%20of%20Increase%20in%20the%20MFS%20Effective%20February%202024.pdf";
        var pagIbigCircularIndexUrl = "https://www.pagibigfund.gov.ph/about_publication_circulars_memberservices.html";
        var birUrl = "https://bir-cdn.bir.gov.ph/local/pdf/Annex%20E%20RR%2011-2018.pdf";
        var birRegulationUrl = "https://bir-cdn.bir.gov.ph/local/pdf/RR%20No.%2011-2018.pdf";
        var semimonthlyBands = new[]
        {
            new RuleBand(0m, 10_417m, 0m, 0m, false),
            new RuleBand(10_417m, 16_667m, 0.15m, 0m, false),
            new RuleBand(16_667m, 33_333m, 0.20m, 0m, false, EmployeeFixed: 937.50m),
            new RuleBand(33_333m, 83_333m, 0.25m, 0m, false, EmployeeFixed: 4_270.70m),
            new RuleBand(83_333m, 333_333m, 0.30m, 0m, false, EmployeeFixed: 16_770.70m),
            new RuleBand(333_333m, decimal.MaxValue, 0.35m, 0m, false, EmployeeFixed: 91_770.70m)
        };

        var schedules = new List<EffectiveRuleSet>
        {
            new(
                RuleAgency.Sss,
                "SSS-2025-EE",
                new DateOnly(2025, 1, 1),
                null,
                sssUrl,
                SourceReviewDate,
                false,
                CreateSssEmployedBands(),
                "Compulsory SSS-covered private-sector employees; monthly remuneration in this v1 model is the employee's recorded basic salary only. The official table maps monthly compensation to MSC; 5% of MSC is employee share, 10% is employer share, plus employer-paid EC of P10 for MSC through P14,500 or P30 from MSC P15,000. The SSS site still identifies this schedule as effective January 1, 2025. Other remuneration components are not represented by this product.",
                null),
            new(
                RuleAgency.PhilHealth,
                "PHIC-2024-Direct-Formal",
                new DateOnly(2024, 1, 1),
                new DateOnly(2024, 12, 31),
                philHealthScheduleUrl,
                SourceReviewDate,
                false,
                [new RuleBand(0m, decimal.MaxValue, 0.025m, 0.025m, false)],
                "Formal-economy direct contributors; monthly basic salary with P10,000 floor and P100,000 ceiling, split equally between employee and employer. CY2024 schedule per the official UHC table.",
                null,
                ContributionFloor: 10_000m,
                ContributionCeiling: 100_000m),
            new(
                RuleAgency.PhilHealth,
                "PHIC-2025-Direct-Formal",
                new DateOnly(2025, 1, 1),
                new DateOnly(2025, 12, 31),
                philHealthUrl,
                SourceReviewDate,
                false,
                [new RuleBand(0m, decimal.MaxValue, 0.025m, 0.025m, false)],
                "Formal-economy direct contributors; CY2025 monthly basic salary (MBS) rate 5%, with P10,000 floor and P100,000 ceiling, split equally between employee and employer. Commission, overtime, allowances, 13th-month pay, bonuses, gratuities and deductions for absence, tardiness, undertime or leave are excluded from MBS by the advisory.",
                null,
                ContributionFloor: 10_000m,
                ContributionCeiling: 100_000m),
            new(
                RuleAgency.PhilHealth,
                "PHIC-2026-DEMO-CARRYFORWARD",
                new DateOnly(2026, 1, 1),
                null,
                philHealthScheduleUrl,
                null,
                true,
                [new RuleBand(0m, decimal.MaxValue, 0.025m, 0.025m, true)],
                "DEMO ONLY — carries forward the CY2025 formal-economy 5% PhilHealth rate and P10,000/P100,000 monthly basic salary limits because no official CY2026 rate was found. NOT OFFICIALLY VERIFIED; never use for real payroll.",
                null,
                ContributionFloor: 10_000m,
                ContributionCeiling: 100_000m,
                DemoOnly: true),
            new(
                RuleAgency.PagIbig,
                "HDMF-Circular-460-2024",
                new DateOnly(2024, 2, 1),
                null,
                pagIbigUrl,
                SourceReviewDate,
                false,
                [
                    new RuleBand(0m, 1_500.01m, 0.01m, 0.02m, false),
                    new RuleBand(1_500.01m, decimal.MaxValue, 0.02m, 0.02m, false)
                ],
                $"Mandatory Pag-IBIG I employee members in the formal private sector. Employee rate is 1% on fund salary at or below P1,500 and 2% above P1,500; employer counterpart is 2%. Contribution base is capped at the P10,000 Maximum Fund Salary effective February 1, 2024. Official Circular 460; circular index: {pagIbigCircularIndexUrl}.",
                null,
                ContributionCeiling: 10_000m),
            new(
                RuleAgency.Bir,
                "BIR-RR11-2018-AnnexE-2023",
                new DateOnly(2023, 1, 1),
                null,
                birUrl,
                SourceReviewDate,
                false,
                semimonthlyBands,
                $"Purely compensation-earning, regular semi-monthly taxable basic compensation only. Calculate compensation paid in that semi-monthly payroll period after excluding mandatory employee contributions, then apply Annex E. Supplementary compensation, benefits classification, cumulative-average/previous-employer exceptions, year-end annualized adjustments and special taxpayer cases are not modeled. Governing regulation: {birRegulationUrl}.",
                new DateOnly(2018, 3, 19))
        };

        return schedules;
    }

    private static IReadOnlyList<RuleBand> CreateSssEmployedBands()
    {
        const int firstMsc = 5_000;
        const int lastMsc = 35_000;
        const int increment = 500;
        var bands = new List<RuleBand>();

        for (var msc = firstMsc; msc <= lastMsc; msc += increment)
        {
            var minimum = msc == firstMsc ? 0m : msc - increment / 2m;
            var maximum = msc == lastMsc ? decimal.MaxValue : msc + increment / 2m;
            var ec = msc <= 14_500 ? 10m : 30m;
            bands.Add(new RuleBand(minimum, maximum, 0.05m, 0.10m, false, EmployerFixed: ec, ContributionBase: msc));
        }

        return bands;
    }
}
