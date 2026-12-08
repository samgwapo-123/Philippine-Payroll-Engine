using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Payroll.Domain;
using Payroll.Web.Models;

namespace Payroll.Web.Data;

public static class StatutoryRuleSeeder
{
    public static async Task SeedMissingSchedulesAsync(ApplicationDbContext db, CancellationToken cancellationToken = default)
    {
        foreach (var schedule in StatutoryRuleCatalog.CreateVerifiedSchedules())
        {
            var existing = await db.StatutoryRules.SingleOrDefaultAsync(
                x => x.Agency == schedule.Agency && x.EffectiveFrom == schedule.EffectiveFrom,
                cancellationToken);

            if (existing is not null)
            {
                // A placeholder seed has never been eligible for approval; replace its values
                // with the source-checked schedule while retaining the same effective date.
                if (existing.NeedsVerification && IsKnownPlaceholder(existing.Version))
                    CopySchedule(schedule, existing);
                continue;
            }

            db.StatutoryRules.Add(ToEntity(schedule));
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static bool IsKnownPlaceholder(string version) =>
        version.Contains("placeholder", StringComparison.OrdinalIgnoreCase)
        || version.Contains("sample", StringComparison.OrdinalIgnoreCase)
        || version.Contains("seed", StringComparison.OrdinalIgnoreCase)
        || version.Contains("pending-verification", StringComparison.OrdinalIgnoreCase);

    private static StatutoryRule ToEntity(EffectiveRuleSet schedule)
    {
        var entity = new StatutoryRule();
        CopySchedule(schedule, entity);
        return entity;
    }

    private static void CopySchedule(EffectiveRuleSet schedule, StatutoryRule entity)
    {
        entity.Agency = schedule.Agency;
        entity.Version = schedule.Version;
        entity.EffectiveFrom = schedule.EffectiveFrom;
        entity.EffectiveTo = schedule.EffectiveTo;
        entity.SourceUrl = schedule.SourceUrl;
        entity.SourcePublishedOn = schedule.SourcePublishedOn;
        entity.Applicability = schedule.Applicability;
        entity.VerifiedOn = schedule.VerifiedOn;
        entity.VerifiedBy = schedule.NeedsVerification ? null : "Official-source review";
        entity.NeedsVerification = schedule.NeedsVerification;
        entity.DemoOnly = schedule.DemoOnly;
        entity.ContributionFloor = schedule.ContributionFloor;
        entity.ContributionCeiling = schedule.ContributionCeiling;
        entity.BandsJson = JsonSerializer.Serialize(schedule.Bands);
    }
}
