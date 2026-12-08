using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Payroll.Domain;
using Payroll.Web.Data;
using Payroll.Web.Models;
using Payroll.Web.Services;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Xunit.Abstractions;

namespace Payroll.Tests;

public sealed class PayrollIntegrationTests
{
    private readonly ITestOutputHelper testOutput;

    public PayrollIntegrationTests(ITestOutputHelper testOutput) => this.testOutput = testOutput;

    [Fact]
    public async Task ConfiguredSupabaseHasRlsOnEveryApplicationTableAndBothRoles()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("PAYROLL_VERIFY_SUPABASE"), "true", StringComparison.OrdinalIgnoreCase))
            return;

        var configuredConnection = Environment.GetEnvironmentVariable("PAYROLL_DATABASE");
        Assert.False(string.IsNullOrWhiteSpace(configuredConnection));

        var connectionOptions = new Npgsql.NpgsqlConnectionStringBuilder(configuredConnection!)
        {
            SslMode = Npgsql.SslMode.Require,
            IncludeErrorDetail = false,
            LogParameters = false
        };
        await using var connection = new Npgsql.NpgsqlConnection(connectionOptions.ConnectionString);
        await connection.OpenAsync();

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT count(*) FILTER (WHERE rowsecurity), count(*) FILTER (WHERE NOT rowsecurity)
                FROM pg_tables
                WHERE schemaname = 'public'
                  AND tablename IN (
                    'AspNetRoles', 'AspNetRoleClaims', 'AspNetUsers', 'AspNetUserClaims',
                    'AspNetUserLogins', 'AspNetUserRoles', 'AspNetUserTokens',
                    'Employees', 'PayPeriods', 'AttendanceRecords', 'PayrollEntries',
                    'StatutoryRules', 'AuditLogs', 'PayrollApprovals'
                  );
                """;
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal(14L, reader.GetInt64(0));
            Assert.Equal(0L, reader.GetInt64(1));
        }

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT count(*)
                FROM "AspNetRoles"
                WHERE "NormalizedName" IN ('OWNER', 'EMPLOYEE');
                """;
            Assert.Equal(2L, (long)(await command.ExecuteScalarAsync())!);
        }

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT
                    EXISTS (SELECT 1 FROM "AspNetUsers" u JOIN "AspNetUserRoles" ur ON ur."UserId" = u."Id" JOIN "AspNetRoles" r ON r."Id" = ur."RoleId" WHERE r."NormalizedName" = 'OWNER'),
                    EXISTS (SELECT 1 FROM "AspNetUsers" u JOIN "AspNetUserRoles" ur ON ur."UserId" = u."Id" JOIN "AspNetRoles" r ON r."Id" = ur."RoleId" WHERE r."NormalizedName" = 'EMPLOYEE');
                """;
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            testOutput.WriteLine($"Supabase Owner account configured: {reader.GetBoolean(0)}");
            testOutput.WriteLine($"Supabase Employee account configured: {reader.GetBoolean(1)}");
        }
    }

    [Fact]
    public void PostgreSqlMigrationSnapshotMatchesTheCurrentModel()
    {
        using var db = new ApplicationDbContextFactory().CreateDbContext([]);
        var migrations = db.GetService<IMigrationsAssembly>();
        var differ = db.GetService<IMigrationsModelDiffer>();
        var initializer = db.GetService<IModelRuntimeInitializer>();
        var snapshotModel = initializer.Initialize(migrations.ModelSnapshot!.Model, designTime: true);
        var currentModel = initializer.Initialize(db.GetService<IDesignTimeModel>().Model, designTime: true);
        var latestMigration = migrations.CreateMigration(migrations.Migrations.Last().Value, db.Database.ProviderName!);
        var latestTargetModel = initializer.Initialize(latestMigration.TargetModel, designTime: true);
        var differences = differ.GetDifferences(
            snapshotModel.GetRelationalModel(),
            currentModel.GetRelationalModel());
        var migrationDifferences = differ.GetDifferences(
            latestTargetModel.GetRelationalModel(),
            currentModel.GetRelationalModel());
        Assert.Empty(differences.Select(operation => operation.GetType().Name));
        Assert.Empty(migrationDifferences.Select(operation => operation.GetType().Name));
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task ApprovedContributionReportSeparatesEmployeeShareTaxAndEmployerCost()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var employee = new Employee { EmployeeNumber = "CAF-001", GivenName = "Mina", FamilyName = "Sample", MonthlySalary = 30_000m, EmploymentStart = new DateOnly(2025, 1, 1) };
        var period = new PayPeriod { StartDate = new DateOnly(2025, 6, 16), EndDate = new DateOnly(2025, 6, 30), PayDate = new DateOnly(2025, 6, 30), CutoffNumber = 2, WorkingDays = 10, State = PayrollState.Released };
        db.Employees.Add(employee);
        db.PayPeriods.Add(period);
        db.PayrollEntries.AddRange(
            new PayrollEntry { Employee = employee, PayPeriod = period, State = PayrollState.Released, GrossPay = 15_000m, EmployeeDeductions = 2_769.95m, EmployerContributions = 3_980m, WithholdingTax = 319.95m, NetPay = 12_230.05m },
            new PayrollEntry { Employee = new Employee { EmployeeNumber = "CAF-002", GivenName = "Ari", FamilyName = "Sample", MonthlySalary = 30_000m, EmploymentStart = new DateOnly(2025, 1, 1) }, PayPeriod = period, State = PayrollState.Voided, GrossPay = 15_000m, EmployeeDeductions = 0m, EmployerContributions = 0m, WithholdingTax = 0m, NetPay = 15_000m });
        await db.SaveChangesAsync();

        var query = db.PayrollEntries.Include(entry => entry.PayPeriod)
            .Where(entry => entry.State == PayrollState.Approved || entry.State == PayrollState.Released)
            .GroupBy(entry => entry.PayPeriod)
            .Select(group => new
            {
                EmployeeShare = group.Sum(entry => entry.EmployeeDeductions - entry.WithholdingTax),
                EmployerShare = group.Sum(entry => entry.EmployerContributions),
                Tax = group.Sum(entry => entry.WithholdingTax),
                Net = group.Sum(entry => entry.NetPay)
            });
        var report = Assert.Single(await query.ToListAsync());

        Assert.Equal(2_450m, report.EmployeeShare);
        Assert.Equal(3_980m, report.EmployerShare);
        Assert.Equal(319.95m, report.Tax);
        Assert.Equal(12_230.05m, report.Net);
    }

    [Fact]
    public async Task VerifiedCalculationPersistsThroughReviewApprovalReleaseAndPayrollReport()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var employee = new Employee
        {
            EmployeeNumber = "CAF-LIFE-001", GivenName = "Mina", FamilyName = "Sample",
            EmploymentStart = new DateOnly(2025, 1, 1), MonthlySalary = 30_000m, Active = true
        };
        var period = new PayPeriod
        {
            StartDate = new DateOnly(2025, 6, 16), EndDate = new DateOnly(2025, 6, 30),
            PayDate = new DateOnly(2025, 6, 30), CutoffNumber = 2, WorkingDays = 10
        };
        var attendance = new AttendanceRecord
        {
            Employee = employee, PayPeriod = period, PaidDays = 10,
            EnteredBy = "owner", EnteredAt = DateTimeOffset.UtcNow
        };
        var rules = StatutoryRuleCatalog.CreateVerifiedSchedules()
            .Where(rule => rule.Applies(period.PayDate) && !rule.NeedsVerification)
            .GroupBy(rule => rule.Agency)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(rule => rule.EffectiveFrom).First());
        var grossPay = new PayrollInput(employee.Id, employee.MonthlySalary,
            new AttendanceInput(10, 10), new AttendanceInput(period.WorkingDays, attendance.PaidDays), period.PayDate)
            .BasicPay(new AttendanceInput(period.WorkingDays, attendance.PaidDays));
        var calculation = new PayrollCalculator(
            [new ScheduleContributionCalculator(RuleAgency.Sss), new ScheduleContributionCalculator(RuleAgency.PhilHealth), new ScheduleContributionCalculator(RuleAgency.PagIbig)],
            new ScheduleWithholdingCalculator())
            .Calculate(grossPay, employee.MonthlySalary, employee.MonthlySalary, employee.MonthlySalary, true, rules);
        var entry = new PayrollEntry
        {
            Employee = employee, PayPeriod = period, State = PayrollState.Draft,
            GrossPay = calculation.GrossPay, EmployeeDeductions = calculation.EmployeeContributions + calculation.WithholdingTax,
            EmployerContributions = calculation.EmployerContributions, WithholdingTax = calculation.WithholdingTax,
            NetPay = calculation.NetPay
        };
        db.AddRange(employee, period, attendance, entry);
        db.AuditLogs.Add(new AuditLog { ActorUserId = "owner", EntityType = "PayrollEntry", EntityId = entry.Id.ToString(), Action = "Drafted" });
        await db.SaveChangesAsync();

        var workflow = new PayrollWorkflow();
        workflow.SubmitForReview();
        entry.State = period.State = PayrollState.ForReview;
        db.AuditLogs.Add(new AuditLog { ActorUserId = "owner", EntityType = "PayrollEntry", EntityId = entry.Id.ToString(), Action = "SubmittedForReview" });
        await db.SaveChangesAsync();

        var ruleVersions = System.Text.Json.JsonSerializer.Serialize(rules.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value.Version));
        var trace = System.Text.Json.JsonSerializer.Serialize(calculation.Components);
        var snapshot = new ApprovedPayrollSnapshot(Guid.NewGuid(), employee.Id, period.PayDate, employee.MonthlySalary,
            period.WorkingDays, attendance.PaidDays, ruleVersions, trace, calculation.GrossPay,
            entry.EmployeeDeductions, calculation.EmployerContributions, calculation.NetPay, "owner", DateTimeOffset.UtcNow);
        workflow.Approve(snapshot);
        entry.State = period.State = PayrollState.Approved;
        entry.SnapshotJson = System.Text.Json.JsonSerializer.Serialize(snapshot);
        entry.ApprovedAt = snapshot.ApprovedAt;
        entry.ApprovedBy = snapshot.ApprovedBy;
        db.PayrollApprovals.Add(new PayrollApproval { PayPeriodId = period.Id, ApproverUserId = "owner", ApprovedAt = snapshot.ApprovedAt });
        db.AuditLogs.Add(new AuditLog { ActorUserId = "owner", EntityType = "PayrollEntry", EntityId = entry.Id.ToString(), Action = "Approved", AfterJson = entry.SnapshotJson });
        await db.SaveChangesAsync();

        workflow.Release();
        entry.State = period.State = PayrollState.Released;
        entry.ReleasedAt = DateTimeOffset.UtcNow;
        db.AuditLogs.Add(new AuditLog { ActorUserId = "owner", EntityType = "PayrollEntry", EntityId = entry.Id.ToString(), Action = "Released" });
        await db.SaveChangesAsync();

        var persisted = await db.PayrollEntries.AsNoTracking().Include(item => item.Employee).Include(item => item.PayPeriod).SingleAsync(item => item.Id == entry.Id);
        Assert.Equal(PayrollState.Released, persisted.State);
        Assert.Equal("CAF-LIFE-001", persisted.Employee.EmployeeNumber);
        Assert.Equal(PayrollState.Released, persisted.PayPeriod.State);
        Assert.Equal(12_230.05m, persisted.NetPay);
        Assert.Contains("SSS-2025-EE", persisted.SnapshotJson);
        Assert.Equal(1, await db.AttendanceRecords.CountAsync(item => item.PayPeriodId == period.Id));
        Assert.Equal(4, await db.AuditLogs.CountAsync(item => item.EntityId == entry.Id.ToString()));
        Assert.Equal(1, await db.PayrollApprovals.CountAsync(item => item.PayPeriodId == period.Id));

        var report = await db.PayrollEntries.AsNoTracking().Where(item => item.PayPeriodId == period.Id && (item.State == PayrollState.Approved || item.State == PayrollState.Released))
            .GroupBy(item => item.PayPeriodId)
            .Select(group => new
            {
                EmployeeShare = group.Sum(item => item.EmployeeDeductions - item.WithholdingTax),
                Tax = group.Sum(item => item.WithholdingTax), EmployerShare = group.Sum(item => item.EmployerContributions), Net = group.Sum(item => item.NetPay)
            }).SingleAsync();
        Assert.Equal(2_450m, report.EmployeeShare);
        Assert.Equal(319.95m, report.Tax);
        Assert.Equal(3_980m, report.EmployerShare);
        Assert.Equal(12_230.05m, report.Net);

        entry.NetPay += 1m;
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task ApprovedPayrollValuesAndVerifiedRuleVersionsAreImmutable()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var employee = new Employee { EmployeeNumber = "CAF-IMM-001", GivenName = "Mina", FamilyName = "Sample", MonthlySalary = 30_000m, EmploymentStart = new DateOnly(2025, 1, 1) };
        var period = new PayPeriod { StartDate = new DateOnly(2025, 6, 16), EndDate = new DateOnly(2025, 6, 30), PayDate = new DateOnly(2025, 6, 30), CutoffNumber = 2, WorkingDays = 10, State = PayrollState.Approved };
        var entry = new PayrollEntry { Employee = employee, PayPeriod = period, State = PayrollState.Approved, SnapshotJson = "{\"gross\":15000}", GrossPay = 15_000m, EmployeeDeductions = 2_769.95m, EmployerContributions = 3_980m, WithholdingTax = 319.95m, NetPay = 12_230.05m, ApprovedAt = DateTimeOffset.UtcNow, ApprovedBy = "owner" };
        var rule = new StatutoryRule { Agency = RuleAgency.Sss, Version = "SSS-verified-test", EffectiveFrom = new DateOnly(2025, 1, 1), SourceUrl = "https://www.sss.gov.ph/", Applicability = "Employed member schedule", VerifiedOn = new DateOnly(2026, 12, 8), NeedsVerification = false, BandsJson = "[]" };
        db.AddRange(employee, period, entry, rule);
        await db.SaveChangesAsync();

        entry.GrossPay = 14_999m;
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
        entry.GrossPay = 15_000m;
        db.Entry(entry).State = EntityState.Unchanged;
        entry.State = PayrollState.Released;
        entry.ReleasedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();

        rule.BandsJson = "[{\"EmployeeRate\":0}]";
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public void PayslipPdfGeneratesAValidPdfForTheApprovedSnapshotValues()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var document = new PayslipPdf(new PayslipPdfData(
            "Mina Sample", "CAF-001", "16–30 Jun 2025", "30 Jun 2025", 15_000m, 1_500m, 750m, 200m, 319.95m, 12_230.05m, "SSS-2025-EE, PHIC-2025-Direct-Formal, HDMF-Circular-460-2024, BIR-RR11-2018-AnnexE-2023"));

        var bytes = document.GeneratePdf();

        Assert.True(bytes.Length > 500);
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(bytes, 0, 5));
    }

    [Fact]
    public void PostgreSqlProviderDiscoversTheRuleMetadataMigration()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(string.Empty).Options;
        using var db = new ApplicationDbContext(options);

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", db.Database.ProviderName);
        Assert.Contains("20261208120000_AddStatutoryRuleApplicability", db.Database.GetMigrations());
        Assert.Contains("20261208160000_AddDemoOnlyRuleFlag", db.Database.GetMigrations());
        Assert.Contains("20261208170000_AddPayrollCorrectionDetails", db.Database.GetMigrations());
        Assert.Contains("20261207152310_InitialPostgreSql", db.Database.GetMigrations());
        Assert.False(db.Database.HasPendingModelChanges());
    }
}
