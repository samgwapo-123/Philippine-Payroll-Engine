using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql;

namespace Payroll.Web.Data;

public sealed class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("PAYROLL_DATABASE");
        if (string.IsNullOrWhiteSpace(connection))
        {
            connection = new NpgsqlConnectionStringBuilder
            {
                Host = "localhost",
                Port = 5432,
                Database = "payroll_engine",
                Username = "payroll_app",
                SslMode = SslMode.Require
            }.ConnectionString;
        }
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(PayrollDatabaseConnection.RequireSsl(connection))
            .Options;
        return new ApplicationDbContext(options);
    }
}
