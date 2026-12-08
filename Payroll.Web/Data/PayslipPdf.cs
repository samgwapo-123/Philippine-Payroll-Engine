using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Payroll.Web.Data;

public sealed record PayslipPdfData(string Employee, string EmployeeNumber, string Period, string PayDate, decimal Gross, decimal Sss, decimal PhilHealth, decimal PagIbig, decimal Tax, decimal Net, string RuleVersions, bool DemoOnly = false, string? DemoWarning = null);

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
        });
        page.Footer().AlignCenter().Text("Private employee information. Verify calculations against applicable official rules.").FontSize(8);
    });
}
