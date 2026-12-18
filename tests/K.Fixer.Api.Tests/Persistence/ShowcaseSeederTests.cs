using K.Fixer.Api.Tests.Infrastructure;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Domain.Users;
using K.Fixer.Persistence;
using K.Fixer.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Tests.Persistence;

/// <summary>The showcase data on a database of its own (the collection's database is not empty).</summary>
[Collection(ApiCollection.Name)]
public sealed class ShowcaseSeederTests(ApiFactory api)
{
    [Fact]
    public async Task ShouldSeedEveryKindOfDataOnceAndConsistently()
    {
        // Arrange
        var database = $"showcase_{Guid.NewGuid():N}";
        var connectionString = await api.Database.CreateDatabaseAsync(database);
        await api.Database.LiquibaseAsync(database, "update");
        AppDbContext NewContext() =>
            new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options);
        var now = api.Clock.GetUtcNow();

        // Act - twice: the second run must add nothing.
        foreach (var _ in new[] { 1, 2 })
        {
            await using var db = NewContext();
            await ReferenceDataSeeder.SeedAsync(db, CancellationToken.None);
            await ShowcaseSeeder.SeedAsync(db, now, 600, CancellationToken.None);
        }

        // Assert
        await using var check = NewContext();

        var buildings = check.Buildings;
        var buildingsPerCompany = await check
            .Companies.IgnoreQueryFilters()
            .Select(c => buildings.Count(b => b.CompanyId == c.Id))
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(160, buildingsPerCompany.Count);
        Assert.All(buildingsPerCompany, n => Assert.InRange(n, 1, 10));
        Assert.Contains(
            await check
                .Companies.Select(c => c.IsActive)
                .Distinct()
                .ToListAsync(TestContext.Current.CancellationToken),
            a => !a
        );

        var users = await check
            .Users.AsNoTracking()
            .Include(u => u.BuildingAssignments)
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(
            [UserRole.CompanyAdmin, UserRole.Technician, UserRole.Resident],
            users.Select(u => u.Role).Distinct().Order()
        );
        Assert.Contains(users, u => u.IsLocked);
        Assert.Contains(users, u => !u.IsActive);
        Assert.Contains(users, u =>
            u.Role == UserRole.Resident && u.CurrentBuildingId(now) is null
        );
        Assert.Contains(users, u => u.BuildingAssignments.Count > 1);
        Assert.Equal(2, await check.AdminUsers.CountAsync(TestContext.Current.CancellationToken));

        var requests = await check
            .MaintenanceRequests.AsNoTracking()
            .Include(r => r.StatusChanges)
            .ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(600, requests.Count);
        var buildingsWithRequests = requests.Select(r => r.BuildingId).Distinct().ToList();
        var companiesWithRequests = await check
            .Buildings.Where(b => buildingsWithRequests.Contains(b.Id))
            .Select(b => b.CompanyId)
            .Distinct()
            .CountAsync(TestContext.Current.CancellationToken);
        Assert.True(
            companiesWithRequests > 50,
            $"Requests in only {companiesWithRequests} companies."
        );
        Assert.Equal(
            Enum.GetValues<MaintenanceStatus>().Order(),
            requests.Select(r => r.Status).Distinct().Order()
        );
        Assert.All(requests, r =>
        {
            Assert.Equal(r.Status == MaintenanceStatus.New, r.StatusChanges.Count == 0);
            if (r.StatusChanges.Count > 0)
                Assert.Equal(r.Status, r.StatusChanges.OrderBy(c => c.Id).Last().NewStatus);
            Assert.True(r.CreatedAt <= now);
            Assert.True(r.ModifiedAt is null || r.ModifiedAt <= now);
            if (r.Status is not (MaintenanceStatus.New or MaintenanceStatus.Cancelled))
                Assert.NotNull(r.AssignedToId);
        });
    }
}
