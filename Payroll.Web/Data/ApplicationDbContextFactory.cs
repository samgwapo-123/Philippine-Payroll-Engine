using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Payroll.Web.Data;

public sealed class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("PAYROLL_DATABASE")
            ?? "Host=localhost;Port=5432;Database=payroll_engine;Username=payroll_app;Password=design_time_only;SSL Mode=Require";
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(PayrollDatabaseConnection.RequireSsl(connection))
            .Options;
        return new ApplicationDbContext(options);
    }
}
