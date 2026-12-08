using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Payroll.Web.Components;
using Payroll.Web.Components.Account;
using Payroll.Web.Data;
using QuestPDF.Fluent;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    var keyDirectory = Path.Combine(builder.Environment.ContentRootPath, ".local-data-protection");
    Directory.CreateDirectory(keyDirectory);
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keyDirectory)).SetApplicationName("PhilippinePayrollEngine");
}

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? Environment.GetEnvironmentVariable("PAYROLL_DATABASE");
var useLocalDevelopmentDatabase = string.IsNullOrWhiteSpace(connectionString) && builder.Environment.IsDevelopment();
if (string.IsNullOrWhiteSpace(connectionString) && !useLocalDevelopmentDatabase)
    throw new InvalidOperationException("Set ConnectionStrings:DefaultConnection or PAYROLL_DATABASE for PostgreSQL.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (useLocalDevelopmentDatabase)
        options.UseSqlite($"Data Source={Path.Combine(builder.Environment.ContentRootPath, ".local-dev-payroll.db")}");
    else
        options.UseNpgsql(connectionString!);
});
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
app.MapGet("/payslips/{entryId:guid}/pdf", async (Guid entryId, ApplicationDbContext db, System.Security.Claims.ClaimsPrincipal principal) =>
{
    var entry = await db.PayrollEntries.Include(x => x.Employee).Include(x => x.PayPeriod).SingleOrDefaultAsync(x => x.Id == entryId);
    if (entry is null) return Results.NotFound();
    var userId = principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    var isOwner = principal.IsInRole("Owner");
    if (!Payroll.Domain.PayslipAccessPolicy.CanView(userId,isOwner,entry.Employee.ApplicationUserId,entry.State==Payroll.Domain.PayrollState.Released)) return Results.Forbid();
    var amounts = SnapshotAmounts.Parse(entry.SnapshotJson);
    var data = new PayslipPdfData($"{entry.Employee.GivenName} {entry.Employee.FamilyName}", entry.Employee.EmployeeNumber,
        $"{entry.PayPeriod.StartDate:dd MMM yyyy} – {entry.PayPeriod.EndDate:dd MMM yyyy}", entry.PayPeriod.PayDate.ToString("dd MMM yyyy"),
        entry.GrossPay, amounts.Sss, amounts.PhilHealth, amounts.PagIbig, entry.WithholdingTax, entry.NetPay, amounts.RuleVersions, amounts.DemoOnly, amounts.DemoWarning);
    return Results.File(new PayslipPdf(data).GeneratePdf(), "application/pdf", $"payslip-{entry.Employee.EmployeeNumber}-{entry.PayPeriod.PayDate:yyyyMMdd}.pdf");
}).RequireAuthorization();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (useLocalDevelopmentDatabase)
    {
        await db.Database.EnsureCreatedAsync();
        await SqliteRuleSchemaCompatibility.EnsureCurrentAsync(db);
    }
    else
        await db.Database.MigrateAsync();
    await StatutoryRuleSeeder.SeedMissingSchedulesAsync(db);
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in new[] { "Owner", "Employee" })
        if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));
    var ownerEmail = builder.Configuration["Bootstrap:OwnerEmail"];
    var ownerPassword = builder.Configuration["Bootstrap:OwnerPassword"];
    if (!string.IsNullOrWhiteSpace(ownerEmail) && !string.IsNullOrWhiteSpace(ownerPassword))
    {
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var owner = await users.FindByEmailAsync(ownerEmail);
        if (owner is null)
        {
            owner = new ApplicationUser { UserName = ownerEmail, Email = ownerEmail, EmailConfirmed = true };
            var created = await users.CreateAsync(owner, ownerPassword);
            if (!created.Succeeded) throw new InvalidOperationException("Configured bootstrap owner could not be created.");
        }
        if (!await users.IsInRoleAsync(owner, "Owner")) await users.AddToRoleAsync(owner, "Owner");
    }
}

app.Run();

public partial class Program { }

internal sealed record SnapshotAmounts(decimal Sss, decimal PhilHealth, decimal PagIbig, string RuleVersions, bool DemoOnly = false, string? DemoWarning = null)
{
    public static SnapshotAmounts Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new(0, 0, 0, "Rule trace not available");
        try { return System.Text.Json.JsonSerializer.Deserialize<SnapshotAmounts>(json, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new(0, 0, 0, "Rule trace not available"); }
        catch (System.Text.Json.JsonException) { return new(0, 0, 0, "Rule trace unavailable"); }
    }
}
