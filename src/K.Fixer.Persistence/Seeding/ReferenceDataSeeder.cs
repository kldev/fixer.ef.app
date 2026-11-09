using K.Fixer.Domain.Maintenance;
using K.Fixer.Domain.Users;
using K.Fixer.Persistence.ReferenceData;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Persistence.Seeding;

/// <summary>Adds the dictionary rows of enum values that are not in the database yet. Safe to run on every start.</summary>
public static class ReferenceDataSeeder
{
    public static async Task SeedAsync(AppDbContext db, CancellationToken ct)
    {
        var roles = await db.Roles.Select(x => x.Id).ToListAsync(ct);
        foreach (var role in Enum.GetValues<UserRole>().Where(r => !roles.Contains((int)r)))
        {
            var (en, pl) = ReferenceNames.Of(role);
            db.Roles.Add(
                new RoleDict
                {
                    Id = (int)role,
                    Role = role.ToString(),
                    NameEn = en,
                    NamePl = pl,
                }
            );
        }

        var statuses = await db.MaintenanceStatuses.Select(x => x.Id).ToListAsync(ct);
        foreach (
            var status in Enum.GetValues<MaintenanceStatus>().Where(s => !statuses.Contains((int)s))
        )
        {
            var (en, pl) = ReferenceNames.Of(status);
            db.MaintenanceStatuses.Add(
                new MaintenanceStatusDict
                {
                    Id = (int)status,
                    Status = status.ToString(),
                    NameEn = en,
                    NamePl = pl,
                }
            );
        }

        var priorities = await db.MaintenancePriorities.Select(x => x.Id).ToListAsync(ct);
        foreach (
            var priority in Enum.GetValues<MaintenancePriority>()
                .Where(p => !priorities.Contains((int)p))
        )
        {
            var (en, pl) = ReferenceNames.Of(priority);
            db.MaintenancePriorities.Add(
                new MaintenancePriorityDict
                {
                    Id = (int)priority,
                    Priority = priority.ToString(),
                    NameEn = en,
                    NamePl = pl,
                }
            );
        }

        await db.SaveChangesAsync(ct);
    }
}
