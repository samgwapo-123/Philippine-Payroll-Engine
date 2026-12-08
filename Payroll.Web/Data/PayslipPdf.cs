using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Payroll.Web.Data;

public sealed record PayslipComponentLine(string Name, decimal Base, decimal EmployeeAmount, decimal EmployerAmount, string Formula, string RuleVersion);
public sealed record PayslipRuleSource(string Agency, string Version, string Url, string EffectiveDates, string Applicability);
public sealed record PayslipPdfData(string Employee, string EmployeeNumber, string Period, string PayDate, decimal Gross, decimal Sss, decimal PhilHealth, decimal PagIbig, decimal Tax, decimal Net, string RuleVersions, IReadOnlyList<PayslipComponentLine>? Components = null, IReadOnlyList<PayslipRuleSource>? Sources = null, string GrossFormula = "Monthly salary ÷ 2 × paid days ÷ cutoff working days", bool DemoOnly = false, string? DemoWarning = null);

public sealed class PayslipPdf(PayslipPdfData data) : IDocument
{
    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;
    public DocumentSettings GetSettings() => DocumentSettings.Default;
    public void Compose(IDocumentContainer container) => container.Page(page =>
    {
        page.Size(PageSizes.A4);
        page.Margin(36);
        page.DefaultTextStyle(x => x.FontFamily(Fonts.Lato).FontSize(10).FontColor("222722"));
        page.Header().Column(c =>
        {
            c.Item().Text("PAYROLL STATEMENT").FontSize(20).SemiBold();
            c.Item().Text("Fictional Cebu café · Payroll computation aid · Not legally certified").FontSize(9).FontColor("59635C");
        });
        page.Content().PaddingVertical(24).Column(c =>
        {
            c.Item().Text(data.Employee).FontSize(15).SemiBold();
            c.Item().Text($"Employee {data.EmployeeNumber} · {data.Period} · Pay date {data.PayDate}");
            if (data.DemoOnly)
                c.Item().PaddingTop(10).Border(1).BorderColor("A12A1F").Padding(8).Text(data.DemoWarning ?? "DEMO ONLY — PhilHealth rate is not officially verified. Not for real payroll.").FontColor("A12A1F").SemiBold();
            c.Item().PaddingTop(18).Table(t =>
            {
                t.ColumnsDefinition(cols => { cols.RelativeColumn(3); cols.RelativeColumn(1); });
                void Row(string label, decimal value) { t.Cell().BorderBottom(1).BorderColor("D8DDD7").Padding(8).Text(label); t.Cell().BorderBottom(1).BorderColor("D8DDD7").Padding(8).AlignRight().Text($"₱{value:N2}"); }
                Row("Gross basic pay", data.Gross); Row("SSS employee share", data.Sss); Row("PhilHealth employee share", data.PhilHealth); Row("Pag-IBIG employee share", data.PagIbig); Row("BIR withholding", data.Tax); Row("Net pay", data.Net);
            });
            c.Item().PaddingTop(18).Text("Rule versions").SemiBold();
            c.Item().Text(data.RuleVersions).FontSize(8).FontColor("59635C");
            c.Item().PaddingTop(12).Text("Computation detail").SemiBold();
            c.Item().Text($"Gross pay: {data.GrossFormula}").FontSize(8);
            if (data.Components is { Count: > 0 })
            {
                c.Item().PaddingTop(6).Table(t =>
                {
                    t.ColumnsDefinition(cols => { cols.RelativeColumn(1); cols.RelativeColumn(2); cols.RelativeColumn(1); cols.RelativeColumn(1); cols.RelativeColumn(1); });
                    void Header(string label) => t.Cell().Background("EEF1ED").Padding(5).Text(label).FontSize(7).SemiBold();
                    Header("Component"); Header("Formula"); Header("Base"); Header("Employee"); Header("Employer");
                    foreach (var part in data.Components)
                    {
                        t.Cell().BorderBottom(1).BorderColor("D8DDD7").Padding(5).Text(part.Name).FontSize(7);
                        t.Cell().BorderBottom(1).BorderColor("D8DDD7").Padding(5).Text($"{part.Formula} · {part.RuleVersion}").FontSize(7);
                        t.Cell().BorderBottom(1).BorderColor("D8DDD7").Padding(5).AlignRight().Text($"₱{part.Base:N2}").FontSize(7);
                        t.Cell().BorderBottom(1).BorderColor("D8DDD7").Padding(5).AlignRight().Text($"₱{part.EmployeeAmount:N2}").FontSize(7);
                        t.Cell().BorderBottom(1).BorderColor("D8DDD7").Padding(5).AlignRight().Text($"₱{part.EmployerAmount:N2}").FontSize(7);
                    }
                });
            }
            c.Item().PaddingTop(12).Text("Official rule sources and applicability").SemiBold();
            if (data.Sources is { Count: > 0 })
                foreach (var source in data.Sources)
                    c.Item().PaddingTop(4).Text($"{source.Agency} · {source.Version} · effective {source.EffectiveDates} · {source.Applicability} · {source.Url}").FontSize(7).FontColor("59635C");
            else
                c.Item().Text("Rule source trace was not included in this historical snapshot.").FontSize(8).FontColor("59635C");
        });
        page.Footer().AlignCenter().Text("Private employee information. Verify calculations against applicable official rules.").FontSize(8);
    });
}
