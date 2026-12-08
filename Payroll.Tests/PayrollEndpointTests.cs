using System.Net;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Payroll.Domain;
using Payroll.Web.Data;
using Payroll.Web.Models;

namespace Payroll.Tests;

public sealed class PayrollEndpointTests
{
    [Fact]
    public async Task ReleasedPayslipEndpointReturnsOnlyTheRequestingEmployeesPdf()
    {
        using var factory = new PayrollWebFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var records = await SeedPayslipsAsync(factory.Services);

        var ownRequest = new HttpRequestMessage(HttpMethod.Get, $"/payslips/{records.EmployeeAReleasedId}/pdf");
        ownRequest.Headers.Add("X-Test-User", "employee-a");
        using var ownResponse = await client.SendAsync(ownRequest);
        Assert.Equal(HttpStatusCode.OK, ownResponse.StatusCode);
        Assert.Equal("application/pdf", ownResponse.Content.Headers.ContentType?.MediaType);
        var pdf = await ownResponse.Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(pdf, 0, 5));

        using var otherResponse = await GetAsEmployeeAsync(client, records.EmployeeBReleasedId, "employee-a");
        Assert.Equal(HttpStatusCode.Forbidden, otherResponse.StatusCode);

        using var ownerResponse = await GetAsEmployeeAsync(client, records.EmployeeBReleasedId, "owner");
        Assert.Equal(HttpStatusCode.OK, ownerResponse.StatusCode);

        using var unreleasedResponse = await GetAsEmployeeAsync(client, records.EmployeeADraftId, "employee-a");
        Assert.Equal(HttpStatusCode.Forbidden, unreleasedResponse.StatusCode);

        using var anonymousResponse = await client.GetAsync($"/payslips/{records.EmployeeAReleasedId}/pdf");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
    }

    [Fact]
    public async Task ExplicitDemoSettingSeedsFictionalEmployeesMaskedIdsAndDistinctPeriodStatesOutsideDevelopment()
    {
        using var factory = new PayrollWebFactory(seedDemoCafe: true);
        _ = factory.Services;
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var employees = await db.Employees.Where(x => x.EmployeeNumber.StartsWith("CAF-")).ToListAsync();
        var states = await db.PayPeriods.Select(x => x.State).Distinct().ToListAsync();

        Assert.Equal(15, employees.Count);
        Assert.All(employees, employee => Assert.StartsWith("FAKE-ID-••••-", employee.GovernmentIdMasked));
        Assert.Contains(PayrollState.Draft, states);
        Assert.Contains(PayrollState.ForReview, states);
        Assert.Contains(PayrollState.Approved, states);
        Assert.Contains(PayrollState.Released, states);
        Assert.Contains(PayrollState.Voided, states);
        Assert.Empty(await db.PayrollEntries.ToListAsync());

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await DemoCafeSeeder.SeedAsync(db, users, "late-employee@example.test", factory.SeedPassword);
        var linkedEmployee = await db.Employees.SingleAsync(x => x.EmployeeNumber == "CAF-001");
        Assert.NotNull(linkedEmployee.ApplicationUserId);
        Assert.NotNull(await users.FindByIdAsync(linkedEmployee.ApplicationUserId!));
    }

    [Fact]
    public async Task SeededOwnerAndEmployeeAccountsCanSignInWithTheirAssignedRoles()
    {
        using var factory = new PayrollWebFactory(seedDemoCafe: true, seedAccounts: true);
        _ = factory.Services;
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var signIn = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var owner = await users.FindByEmailAsync("owner-seed@example.test");
        var employee = await users.FindByEmailAsync("employee-seed@example.test");
        Assert.NotNull(owner);
        Assert.NotNull(employee);
        Assert.True(await users.IsInRoleAsync(owner, "Owner"));
        Assert.True(await users.IsInRoleAsync(employee, "Employee"));
        Assert.True((await signIn.CheckPasswordSignInAsync(owner, factory.SeedPassword!, lockoutOnFailure: false)).Succeeded);
        Assert.True((await signIn.CheckPasswordSignInAsync(employee, factory.SeedPassword!, lockoutOnFailure: false)).Succeeded);
    }

    [Fact]
    public async Task ConfiguredDataProtectionKeyRingPersistsInTheDatabase()
    {
        using var factory = new PayrollWebFactory(useDatabaseDataProtection: true);
        Assert.True(factory.Services.GetRequiredService<IConfiguration>().GetValue<bool>("DataProtection:UseDatabase"));
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
        var repository = scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<KeyManagementOptions>>().Value.XmlRepository;
        Assert.Contains("EntityFrameworkCoreXmlRepository", repository?.GetType().Name ?? "");
        var protector = provider.CreateProtector("Payroll.Tests.Persistence");
        var protectedValue = protector.Protect("persistent-key-check");

        Assert.Equal("persistent-key-check", protector.Unprotect(protectedValue));
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.NotEmpty(await db.DataProtectionKeys.AsNoTracking().ToListAsync());
    }

    private static async Task<HttpResponseMessage> GetAsEmployeeAsync(HttpClient client, Guid entryId, string userId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/payslips/{entryId}/pdf");
        request.Headers.Add("X-Test-User", userId);
        return await client.SendAsync(request);
    }

    private static async Task<PayslipIds> SeedPayslipsAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userA = new ApplicationUser { Id = "employee-a", UserName = "employee-a", NormalizedUserName = "EMPLOYEE-A", EmailConfirmed = true };
        var userB = new ApplicationUser { Id = "employee-b", UserName = "employee-b", NormalizedUserName = "EMPLOYEE-B", EmailConfirmed = true };
        db.Users.AddRange(userA, userB);

        var employeeA = new Employee { EmployeeNumber = "CAF-E2E-001", GivenName = "Mina", FamilyName = "Sample", ApplicationUserId = userA.Id, EmploymentStart = new DateOnly(2025, 1, 1), MonthlySalary = 30_000m };
        var employeeB = new Employee { EmployeeNumber = "CAF-E2E-002", GivenName = "Ari", FamilyName = "Sample", ApplicationUserId = userB.Id, EmploymentStart = new DateOnly(2025, 1, 1), MonthlySalary = 30_000m };
        var period = new PayPeriod { StartDate = new DateOnly(2025, 6, 16), EndDate = new DateOnly(2025, 6, 30), PayDate = new DateOnly(2025, 6, 30), CutoffNumber = 2, WorkingDays = 10, State = PayrollState.Released };
        db.PayPeriods.Add(period);

        var releasedA = CreateEntry(employeeA, period, PayrollState.Released);
        var draftA = CreateEntry(employeeA, period, PayrollState.Draft);
        var releasedB = CreateEntry(employeeB, period, PayrollState.Released);
        db.PayrollEntries.AddRange(releasedA, draftA, releasedB);
        await db.SaveChangesAsync();
        return new(releasedA.Id, draftA.Id, releasedB.Id);
    }

    private static PayrollEntry CreateEntry(Employee employee, PayPeriod period, PayrollState state) => new()
    {
        Employee = employee,
        PayPeriod = period,
        State = state,
        GrossPay = 15_000m,
        EmployeeDeductions = 2_769.95m,
        EmployerContributions = 3_980m,
        WithholdingTax = 319.95m,
        NetPay = 12_230.05m,
        SnapshotJson = "{\"sss\":1500,\"philHealth\":750,\"pagIbig\":200,\"ruleVersions\":\"verified-fixtures\"}",
        ApprovedBy = "owner",
        ApprovedAt = DateTimeOffset.UtcNow,
        ReleasedAt = state == PayrollState.Released ? DateTimeOffset.UtcNow : null
    };

    private sealed record PayslipIds(Guid EmployeeAReleasedId, Guid EmployeeADraftId, Guid EmployeeBReleasedId);

    private sealed class PayrollWebFactory : WebApplicationFactory<Program>
    {
        private readonly bool seedDemoCafe;
        private readonly string contentRoot = Path.Combine(Path.GetTempPath(), $"ph-payroll-e2e-{Guid.NewGuid():N}");
        private readonly bool seedAccounts;
        private readonly bool useDatabaseDataProtection;
        public string? SeedPassword { get; } = Convert.ToBase64String(RandomNumberGenerator.GetBytes(36)) + "aA1!";

        public PayrollWebFactory(bool seedDemoCafe = false, bool seedAccounts = false, bool useDatabaseDataProtection = false)
        {
            this.seedDemoCafe = seedDemoCafe;
            this.seedAccounts = seedAccounts;
            this.useDatabaseDataProtection = useDatabaseDataProtection;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            Directory.CreateDirectory(contentRoot);
            builder.UseEnvironment("Testing");
            builder.UseSetting("Testing:UseSqlite", "true");
            builder.UseSetting("DataProtection:UseDatabase", useDatabaseDataProtection.ToString());
            builder.UseContentRoot(contentRoot);
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                var values = new Dictionary<string, string?>
                {
                    ["Testing:UseSqlite"] = "true",
                    ["DemoCafe:Enabled"] = seedDemoCafe.ToString(),
                    ["DataProtection:UseDatabase"] = useDatabaseDataProtection.ToString()
                };
                if (seedAccounts)
                {
                    values["Bootstrap:OwnerEmail"] = "owner-seed@example.test";
                    values["Bootstrap:OwnerPassword"] = SeedPassword;
                    values["DemoCafe:EmployeeEmail"] = "employee-seed@example.test";
                    values["DemoCafe:EmployeePassword"] = SeedPassword;
                }
                configuration.AddInMemoryCollection(values);
            });
            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "PayrollTest";
                    options.DefaultChallengeScheme = "PayrollTest";
                    options.DefaultForbidScheme = "PayrollTest";
                }).AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>("PayrollTest", _ => { });
            });
        }
    }

    private sealed class HeaderAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var userId = Request.Headers["X-Test-User"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(userId))
                return Task.FromResult(AuthenticateResult.NoResult());

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Name, userId),
                new Claim(ClaimTypes.Role, userId == "owner" ? "Owner" : "Employee")
            };
            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
