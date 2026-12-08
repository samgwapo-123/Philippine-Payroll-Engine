using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Payroll.Web.Components;
using Payroll.Web.Components.Account;
using Payroll.Web.Data;
using Payroll.Web.Models;
using Payroll.Web.Services;
using QuestPDF.Fluent;

var builder = WebApplication.CreateBuilder(args);
var isRender = string.Equals(Environment.GetEnvironmentVariable("RENDER"), "true", StringComparison.OrdinalIgnoreCase);
var renderPort = Environment.GetEnvironmentVariable("PORT");
var servicePort = int.TryParse(renderPort, out var configuredPort)
    && configuredPort is > 0 and < 65536
        ? configuredPort
        : 10000;
builder.WebHost.UseUrls($"http://0.0.0.0:{servicePort}");
if (isRender)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        options.ForwardLimit = 1;
    });
}

var dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
var persistDataProtectionKeysToDatabase = builder.Configuration.GetValue<bool>("DataProtection:UseDatabase");
if (persistDataProtectionKeysToDatabase)
{
    builder.Services.AddDataProtection()
        .PersistKeysToDbContext<ApplicationDbContext>()
        .SetApplicationName("PhilippinePayrollEngine");
}
else if (builder.Environment.IsDevelopment() || !string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    var keyDirectory = dataProtectionKeysPath is null
        ? Path.Combine(builder.Environment.ContentRootPath, ".local-data-protection")
        : Path.GetFullPath(dataProtectionKeysPath, builder.Environment.ContentRootPath);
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

var connectionString = builder.Configuration["PAYROLL_DATABASE"];
var useIsolatedTestDatabase = (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"))
    && builder.Configuration.GetValue<bool>("Testing:UseSqlite");
if (string.IsNullOrWhiteSpace(connectionString) && !useIsolatedTestDatabase)
    throw new InvalidOperationException("Set PAYROLL_DATABASE to the PostgreSQL session pooler connection string.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (useIsolatedTestDatabase)
        options.UseSqlite($"Data Source={Path.Combine(builder.Environment.ContentRootPath, ".test-payroll.db")}");
    else
        options.UseNpgsql(PayrollDatabaseConnection.RequireSsl(connectionString!));
});
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version2;
        options.Password.RequiredLength = 6;
        options.Password.RequiredUniqueChars = 1;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseForwardedHeaders();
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
if (!isRender)
    app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();
app.MapGet("/healthz", (ILogger<Program> logger) =>
{
    logger.LogInformation("Health check request received for /healthz; returning HTTP 200.");
    return Results.Ok(new { status = "ok" });
}).AllowAnonymous();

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
        entry.GrossPay, amounts.Sss, amounts.PhilHealth, amounts.PagIbig, entry.WithholdingTax, entry.NetPay, amounts.RuleVersions,
        amounts.Components, amounts.Sources, amounts.GrossFormula, amounts.DemoOnly, amounts.DemoWarning);
    return Results.File(new PayslipPdf(data).GeneratePdf(), "application/pdf", $"payslip-{entry.Employee.EmployeeNumber}-{entry.PayPeriod.PayDate:yyyyMMdd}.pdf");
}).RequireAuthorization();

var databaseInitializationStage = "create scope";
try
{
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (useIsolatedTestDatabase)
            await db.Database.EnsureCreatedAsync();
        else
        {
            var hasPendingModelChanges = db.Database.HasPendingModelChanges();
            app.Logger.LogInformation(
                "Database model snapshot check: PendingChanges={PendingChanges}.",
                hasPendingModelChanges);
            databaseInitializationStage = "apply migrations";
            await db.Database.MigrateAsync();
        }
        databaseInitializationStage = "seed rule schedules";
        await StatutoryRuleSeeder.SeedMissingSchedulesAsync(db);
        databaseInitializationStage = "create identity roles";
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Owner", "Employee" })
            if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));
        var ownerEmail = builder.Configuration["Bootstrap:OwnerEmail"];
        var ownerPassword = builder.Configuration["Bootstrap:OwnerPassword"];
        if (!string.IsNullOrWhiteSpace(ownerEmail) && !string.IsNullOrWhiteSpace(ownerPassword))
        {
            databaseInitializationStage = "seed owner account";
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var owner = await users.FindByEmailAsync(ownerEmail);
            if (owner is null)
            {
                owner = new ApplicationUser { UserName = ownerEmail, Email = ownerEmail, EmailConfirmed = true };
                var created = await users.CreateAsync(owner, ownerPassword);
                if (!created.Succeeded)
                {
                    var errorCodes = created.Errors.Select(error => error.Code).ToArray();
                    app.Logger.LogError(
                        "Bootstrap Owner account creation failed validation. IdentityErrorCodes={IdentityErrorCodes}",
                        errorCodes);
                    throw new InvalidOperationException("Configured bootstrap owner could not be created.");
                }
            }
            if (!await users.IsInRoleAsync(owner, "Owner")) await users.AddToRoleAsync(owner, "Owner");
        }
        if (builder.Configuration.GetValue<bool>("DemoCafe:Enabled"))
        {
            databaseInitializationStage = "seed demo employees";
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            await DemoCafeSeeder.SeedAsync(db, users, builder.Configuration["DemoCafe:EmployeeEmail"], builder.Configuration["DemoCafe:EmployeePassword"]);
        }
    }
}
catch (Exception exception)
{
    var rootException = exception.GetBaseException();
    var sqlState = rootException is Npgsql.PostgresException postgresException
        ? postgresException.SqlState
        : "unavailable";
    var failureFrames = string.Join(" > ", new System.Diagnostics.StackTrace(exception, false)
        .GetFrames()?
        .Select(frame => frame.GetMethod())
        .Where(method => method is not null)
        .Take(5)
        .Select(method => $"{method!.DeclaringType?.Name}.{method.Name}") ?? []);
    app.Logger.LogError(
        "Database initialization failed at {Stage}. RootType={RootType}; SqlState={SqlState}; Frames={Frames}; connection details are redacted.",
        databaseInitializationStage,
        rootException.GetType().Name,
        sqlState,
        failureFrames);
    throw new InvalidOperationException("Database initialization failed. The configured connection details are redacted.");
}

app.Run();

public partial class Program { }

internal sealed record SnapshotAmounts(decimal Sss, decimal PhilHealth, decimal PagIbig, string RuleVersions, bool DemoOnly = false, string? DemoWarning = null,
    IReadOnlyList<PayslipComponentLine>? Components = null, IReadOnlyList<PayslipRuleSource>? Sources = null, string GrossFormula = "Monthly salary ÷ 2 × paid days ÷ cutoff working days")
{
    public static SnapshotAmounts Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new(0, 0, 0, "Rule trace not available");
        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(json);
            var root = document.RootElement;
            decimal Amount(string property) => root.TryGetProperty(property, out var value) && value.TryGetDecimal(out var amount) ? amount : 0m;
            string Text(string property, string fallback = "") => root.TryGetProperty(property, out var value) && value.ValueKind == System.Text.Json.JsonValueKind.String ? value.GetString() ?? fallback : fallback;
            var components = root.TryGetProperty("components", out var componentArray)
                ? System.Text.Json.JsonSerializer.Deserialize<List<PayslipComponentLine>>(componentArray.GetRawText(), new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                : null;
            var sources = root.TryGetProperty("ruleSources", out var sourceArray)
                ? System.Text.Json.JsonSerializer.Deserialize<List<SnapshotRuleSource>>(sourceArray.GetRawText(), new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })?
                    .Select(source => new PayslipRuleSource(source.Agency, source.Version, source.SourceUrl, $"{source.EffectiveFrom:yyyy-MM-dd} – {source.EffectiveTo?.ToString("yyyy-MM-dd") ?? "open"}", source.Applicability)).ToList()
                : null;
            return new(Amount("sss"), Amount("philHealth"), Amount("pagIbig"), Text("ruleVersions", "Rule trace not available"),
                root.TryGetProperty("demoOnly", out var demo) && demo.ValueKind == System.Text.Json.JsonValueKind.True,
                Text("demoWarning"), components, sources, Text("grossFormula", "Monthly salary ÷ 2 × paid days ÷ cutoff working days"));
        }
        catch (System.Text.Json.JsonException) { return new(0, 0, 0, "Rule trace unavailable"); }
    }

    private sealed record SnapshotRuleSource(string Agency, string Version, string SourceUrl, DateOnly EffectiveFrom, DateOnly? EffectiveTo, string Applicability);
}
