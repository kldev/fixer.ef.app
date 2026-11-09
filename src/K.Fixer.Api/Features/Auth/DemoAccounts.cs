using K.Fixer.Domain.Users;
using K.Fixer.Persistence;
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

    public sealed record Account(
        UserRole Role,
        Guid UserId,
        string UserName,
        string FullName,
        string? Email,
        Guid? CompanyId,
        string? CompanyName
    );

    public static async Task<Account?> FindAsync(
        AppDbContext db,
        UserRole role,
        CancellationToken ct
    ) =>
        role == UserRole.Admin
            ? await db
                .AdminUsers.AsNoTracking()
                .OrderByDescending(a => a.Gid == FixedUserGuids.Admin)
                .ThenBy(a => a.Id)
                .Select(a => new Account(
                    UserRole.Admin,
                    a.Gid,
                    a.UserName,
                    a.FullName,
                    null,
                    null,
                    null
                ))
                .FirstOrDefaultAsync(ct)
            : await (
                from u in db.Users.AsNoTracking()
                join c in db.Companies on u.CompanyId equals c.Id
                where u.Role == role && u.IsActive && !u.IsLocked && c.IsActive
                orderby c.Gid == CompanyGuids.Acme descending, u.Id
                select new Account(role, u.Gid, u.Email, u.FullName, u.Email, c.Gid, c.Name)
            ).FirstOrDefaultAsync(ct);

    public static ProblemHttpResult Disabled() =>
        TypedResults.Problem(
            title: "Demo sign-in is turned off.",
            statusCode: StatusCodes.Status404NotFound,
            extensions: new Dictionary<string, object?> { ["code"] = "auth.demo-disabled" }
        );
}
