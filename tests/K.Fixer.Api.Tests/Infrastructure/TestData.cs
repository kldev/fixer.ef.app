using K.Fixer.Api.Common.Auth;
using K.Fixer.Domain.Buildings;
using K.Fixer.Domain.Companies;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Tests.Infrastructure;

public sealed record TestUser(
    Guid UserId,
    long Id,
    UserRole Role,
    string FullName,
    string? Email,
    Guid? CompanyId
);

/// <summary>A fresh company with one building and one person in every role; the resident lives in the building.</summary>
public sealed record TestCompany(
    Guid CompanyId,
    long Id,
    string Name,
    Guid BuildingId,
    long BuildingDbId,
    TestUser Admin,
    TestUser Technician,
    TestUser Resident
);

public static class TestData
{
    public const string Password = "correct horse battery staple";

    /// <summary>Hashed once: BCrypt with work factor 12 takes a moment.</summary>
    public static readonly string PasswordHash = PasswordVerifier.Hash(Password);

    public static string Unique(string prefix) => $"{prefix} {Guid.NewGuid():N}";

    public static string UniqueTaxId() =>
        Random.Shared.NextInt64(1_000_000_000, 9_999_999_999).ToString();

    public static TestUser PlatformAdmin { get; } =
        new(Guid.NewGuid(), 0, UserRole.Admin, "Platform Admin", null, null);

    extension(ApiFactory api)
    {
        public async Task<TestCompany> CreateCompanyAsync()
        {
            var now = api.Clock.GetUtcNow();
            return await api.InDbAsync(async db =>
            {
                var company = Company.Register(
                    new CompanyDetails(Unique("Company"), UniqueTaxId(), null, null),
                    now
                );
                db.Companies.Add(company);
                await db.SaveChangesAsync();

                var building = Building.Register(
                    company.Id,
                    Unique("Building"),
                    "1 Test Street, Warsaw",
                    now
                );
                db.Buildings.Add(building);
                await db.SaveChangesAsync();

                var admin = NewUser(company.Id, UserRole.CompanyAdmin, now);
                var technician = NewUser(company.Id, UserRole.Technician, now);
                var resident = NewUser(company.Id, UserRole.Resident, now);
                resident.MoveInto(building.Id, now.AddDays(-30), to: null, now);
                db.Users.AddRange(admin, technician, resident);
                await db.SaveChangesAsync();

                return new TestCompany(
                    company.Gid,
                    company.Id,
                    company.Name,
                    building.Gid,
                    building.Id,
                    ToTestUser(admin, company.Gid),
                    ToTestUser(technician, company.Gid),
                    ToTestUser(resident, company.Gid)
                );
            });
        }

        public async Task<TestUser> AddUserAsync(
            TestCompany company,
            UserRole role,
            Action<User>? change = null
        )
        {
            var now = api.Clock.GetUtcNow();
            return await api.InDbAsync(async db =>
            {
                var user = NewUser(company.Id, role, now);
                change?.Invoke(user);
                db.Users.Add(user);
                await db.SaveChangesAsync();
                return ToTestUser(user, company.CompanyId);
            });
        }

        public Task AddBuildingAsync(TestCompany company, string name) =>
            api.InDbAsync(async db =>
            {
                db.Buildings.Add(
                    Building.Register(company.Id, name, "2 Test Street", api.Clock.GetUtcNow())
                );
                await db.SaveChangesAsync();
            });

        /// <summary>A request reported by the company's resident, moved along by <paramref name="moveAlong"/> (assign, start...).</summary>
        public async Task<Guid> ReportRequestAsync(
            TestCompany company,
            Action<MaintenanceRequest, TestCompany, DateTimeOffset>? moveAlong = null
        )
        {
            var now = api.Clock.GetUtcNow();
            return await api.InDbAsync(async db =>
            {
                var request = MaintenanceRequest.Report(
                    company.BuildingDbId,
                    company.Resident.Id,
                    Unique("Leak"),
                    "Water under the sink",
                    now
                );
                moveAlong?.Invoke(request, company, now);
                db.MaintenanceRequests.Add(request);
                await db.SaveChangesAsync();
                return request.Gid;
            });
        }

        public Task<MaintenanceRequest> LoadRequestAsync(Guid requestId) =>
            api.InDbAsync(db =>
                db.MaintenanceRequests.AsNoTracking()
                    .Include(r => r.StatusChanges)
                    .SingleAsync(r => r.Gid == requestId)
            );
    }

    // Common moves for arranging a request in a given status.
    public static void Assigned(MaintenanceRequest r, TestCompany c, DateTimeOffset now) =>
        r.AssignTo(c.Technician.Id, c.Admin.Id, now);

    public static void InProgress(MaintenanceRequest r, TestCompany c, DateTimeOffset now)
    {
        Assigned(r, c, now);
        r.Start(c.Technician.Id, now);
    }

    public static void Completed(MaintenanceRequest r, TestCompany c, DateTimeOffset now)
    {
        InProgress(r, c, now);
        r.Complete(c.Technician.Id, "Replaced the seal", now);
    }

    private static User NewUser(long companyId, UserRole role, DateTimeOffset now) =>
        User.Create(
            companyId,
            $"{role.ToString().ToLowerInvariant()[..4]}-{Guid.NewGuid():N}@t.io",
            $"{role} {Guid.NewGuid().ToString()[..8]}",
            PasswordHash,
            role,
            now
        );

    private static TestUser ToTestUser(User user, Guid companyId) =>
        new(user.Gid, user.Id, user.Role, user.FullName, user.Email, companyId);
}
