namespace Payroll.Web.Models;

public sealed record PayslipComponentLine(string Name, decimal Base, decimal EmployeeAmount, decimal EmployerAmount, string Formula, string RuleVersion);
public sealed record PayslipRuleSource(string Agency, string Version, string Url, string EffectiveDates, string Applicability);
public sealed record PayslipPdfData(string Employee, string EmployeeNumber, string Period, string PayDate, decimal Gross, decimal Sss, decimal PhilHealth, decimal PagIbig, decimal Tax, decimal Net, string RuleVersions, IReadOnlyList<PayslipComponentLine>? Components = null, IReadOnlyList<PayslipRuleSource>? Sources = null, string GrossFormula = "Monthly salary ÷ 2 × paid days ÷ cutoff working days", bool DemoOnly = false, string? DemoWarning = null);
