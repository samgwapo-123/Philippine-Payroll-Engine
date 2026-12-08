using Npgsql;

namespace Payroll.Web.Data;

internal static class PayrollDatabaseConnection
{
    public static string RequireSsl(string configuredConnectionString)
    {
        try
        {
            var builder = new NpgsqlConnectionStringBuilder(configuredConnectionString)
            {
                SslMode = SslMode.Require,
                IncludeErrorDetail = false,
                LogParameters = false
            };

            return builder.ConnectionString;
        }
        catch (ArgumentException)
        {
            throw new InvalidOperationException("PAYROLL_DATABASE must be a valid PostgreSQL key-value connection string. The configured value has been redacted.");
        }
    }
}
