using System.Data;
using Microsoft.EntityFrameworkCore;

namespace Payroll.Web.Data;

public static class SqliteRuleSchemaCompatibility
{
    public static async Task EnsureCurrentAsync(ApplicationDbContext db, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(db.Database.ProviderName, "Microsoft.EntityFrameworkCore.Sqlite", StringComparison.Ordinal))
            return;

        var connection = db.Database.GetDbConnection();
        var wasClosed = connection.State == ConnectionState.Closed;
        if (wasClosed)
            await connection.OpenAsync(cancellationToken);

        try
        {
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA table_info('StatutoryRules');";
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                    columns.Add(reader.GetString(1));
            }

            var additions = new (string Name, string Declaration)[]
            {
                ("Applicability", "TEXT NOT NULL DEFAULT ''"),
                ("ContributionCeiling", "TEXT NULL"),
                ("ContributionFloor", "TEXT NULL"),
                ("SourcePublishedOn", "TEXT NULL"),
                ("DemoOnly", "INTEGER NOT NULL DEFAULT 0"),
                ("CorrectionPaidDays", "INTEGER NULL"),
                ("CorrectionReason", "TEXT NULL")
            };

            foreach (var (name, declaration) in additions)
            {
                if (columns.Contains(name))
                    continue;

                await using var alter = connection.CreateCommand();
                alter.CommandText = $"ALTER TABLE \"StatutoryRules\" ADD COLUMN \"{name}\" {declaration};";
                await alter.ExecuteNonQueryAsync(cancellationToken);
            }
        }
        finally
        {
            if (wasClosed)
                await connection.CloseAsync();
        }
    }
}
