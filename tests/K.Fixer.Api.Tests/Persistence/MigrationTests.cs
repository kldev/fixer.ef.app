using K.Fixer.Api.Tests.Infrastructure;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Persistence;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Tests.Persistence;

/// <summary>
/// The RichDomainModel changeset (db/changelog, Liquibase) on data the previous version wrote: requests without a building (0),
/// "no technician" stored as 0 and the reporter only in created_by_user_id.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class MigrationTests(ApiFactory api)
{
    [Fact]
    public async Task ShouldBackfillRequestsWrittenByThePreviousVersion()
    {
        // Arrange - a database of its own, migrated by Liquibase only up to the previous version.
        var database = $"migration_{Guid.NewGuid():N}";
        var connectionString = await api.Database.CreateDatabaseAsync(database);
        await api.Database.LiquibaseAsync(database, "update-count", "--count=1");
        await using var db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options
        );

        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO company (id, name, tax_id, is_active, gid, created_at, is_deleted)
            VALUES (1, 'Old Co', '123', true, gen_random_uuid(), now(), false);
            INSERT INTO building (id, name, address, is_active, company_id, gid, created_at, is_deleted)
            VALUES (10, 'Old building', 'Street 1', true, 1, gen_random_uuid(), now(), false),
                   (11, 'New building', 'Street 2', true, 1, gen_random_uuid(), now(), false);
            INSERT INTO users (id, email, full_name, password, is_active, is_locked, role, company_id, gid, created_at, is_deleted)
            VALUES (100, 'resident@old.co', 'Resident', 'x', true, false, 'Resident', 1, gen_random_uuid(), now(), false),
                   (101, 'tech@old.co', 'Tech', 'x', true, false, 'Technician', 1, gen_random_uuid(), now(), false);
            -- lived in building 10 until 2026-02-01, in 11 since then
            INSERT INTO resident_building_assignments (building_id, user_id, from_date, to_date, gid, created_at, is_deleted)
            VALUES (10, 100, '2025-01-01', '2026-02-01', gen_random_uuid(), now(), false),
                   (11, 100, '2026-02-01', null, gen_random_uuid(), now(), false);
            INSERT INTO maintenance_requests
                (id, building_id, assigned_to_id, title, description, status, priority, gid, created_at, created_by_user_id, is_deleted)
            VALUES (1000, 0, 0, 'Reported in January', 'd', 'New', 'Low', gen_random_uuid(), '2026-01-10', 100, false),
                   (1001, 0, 101, 'Reported in March', 'd', 'Assigned', 'Low', gen_random_uuid(), '2026-03-10', 100, false);
            INSERT INTO maintenance_requests_change_status_log
                (maintenance_request_id, old_status, new_status, change_date_at_utc, gid, created_at, created_by_user_id, is_deleted)
            VALUES (1001, 'New', 'Assigned', '2026-03-11', gen_random_uuid(), '2026-03-11', 101, false);
            """,
            TestContext.Current.CancellationToken
        );

        // Act - the rest of the changelog, as a deployment would run it.
        await api.Database.LiquibaseAsync(database, "update");

        // Assert
        var requests = await db
            .MaintenanceRequests.AsNoTracking()
            .Include(r => r.StatusChanges)
            .OrderBy(r => r.Id)
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.Collection(
            requests,
            january =>
            {
                Assert.Equal(10, january.BuildingId); // the building at the time of the report
                Assert.Equal(100, january.ReportedById);
                Assert.Null(january.AssignedToId);
            },
            march =>
            {
                Assert.Equal(11, march.BuildingId);
                Assert.Equal(101, march.AssignedToId);
                Assert.Equal(
                    MaintenanceStatus.Assigned,
                    Assert.Single(march.StatusChanges).NewStatus
                );
            }
        );

        await db.Database.EnsureDeletedAsync(TestContext.Current.CancellationToken);
    }
}
