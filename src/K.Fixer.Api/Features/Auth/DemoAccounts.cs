using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Errors;
using K.Fixer.Domain.Users;
using K.Fixer.Persistence;
using K.Fixer.Persistence.Queries;
using K.Fixer.Persistence.Seeding.FixedValue;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.Auth;

/// <summary>
/// The account behind each role's demo button: the seeded platform admin, and for company roles the first active,
/// unlocked user of Acme (the seeded company with buildings and requests), else of any company.
/// </summary>
internal static class DemoAccounts
{
    public static readonly UserRole[] Roles =
    [
        UserRole.Admin,
        UserRole.CompanyAdmin,
        UserRole.Technician,
        UserRole.Resident,
    ];

    public sealed record Account(CurrentUser User, string UserName, string? CompanyName);

    extension(AppDbContext db)
    {
        public Task<Account?> FindDemoAccountAsync(UserRole role, CancellationToken ct) =>
            role == UserRole.Admin
                ? db.FindPlatformAdminAsync(ct)
                : db.FindCompanyUserAsync(role, ct);

        private Task<Account?> FindPlatformAdminAsync(CancellationToken ct) =>
            db
                .AdminUsers.OrderByDescending(a => a.Gid == FixedUserGuids.Admin)
                .ThenBy(a => a.Id)
                .Select(a => new Account(
                    new CurrentUser(a.Gid, UserRole.Admin, a.FullName, null, null),
                    a.UserName,
                    null
                ))
                .FirstOrDefaultAsync(ct);

        private Task<Account?> FindCompanyUserAsync(UserRole role, CancellationToken ct) =>
            (
                from u in db.Users.WhoCanSignIn()
                join c in db.Companies on u.CompanyId equals c.Id
                where u.Role == role && c.IsActive
                orderby c.Gid == CompanyGuids.Acme descending, u.Id
                select new Account(
                    new CurrentUser(u.Gid, role, u.FullName, u.Email, c.Gid),
                    u.Email,
                    c.Name
                )
            ).FirstOrDefaultAsync(ct);
    }

    public static ProblemHttpResult Disabled() =>
        ApiProblem.Of(
            StatusCodes.Status404NotFound,
            "auth.demo-disabled",
            "Demo sign-in is turned off."
        );
}
