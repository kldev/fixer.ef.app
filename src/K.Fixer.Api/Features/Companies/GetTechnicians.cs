using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Domain.Users;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.Companies;

public static class GetTechnicians
{
    public sealed record Response(Guid TechnicianId, string FullName, string Email, bool IsActive);

    // GET /api/v1/companies/{companyId}/technicians - platform admin, any company.
    internal static void MapForPlatform(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.Companies.Technicians, PlatformEndpoint)
            .WithName("Get company technicians")
            .WithSummary("Get the technicians of a company")
            .ProducesStandardErrors();

    // GET /api/v1/my-company/technicians - company admin, own company.
    internal static void MapForCompanyAdmin(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.MyCompany.Technicians, CompanyAdminEndpoint)
            .WithName("Get my company technicians")
            .WithSummary("Get the technicians of my company")
            .WithDescription(
                "Active technicians are the ones a maintenance request can be assigned to."
            )
            .ProducesStandardErrors();

    private static async Task<Results<Ok<IReadOnlyList<Response>>, NotFound>> PlatformEndpoint(
        Guid companyId,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var id = await db
            .Companies.Where(c => c.Gid == companyId)
            .Select(c => (long?)c.Id)
            .SingleOrDefaultAsync(ct);
        return id is { } found
            ? TypedResults.Ok(await Technicians(db, found, ct))
            : TypedResults.NotFound();
    }

    private static async Task<Ok<IReadOnlyList<Response>>> CompanyAdminEndpoint(
        CurrentUser user,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var actor = await db.GetActorAsync(user, ct);
        return TypedResults.Ok(await Technicians(db, actor.CompanyId, ct));
    }

    private static async Task<IReadOnlyList<Response>> Technicians(
        AppDbContext db,
        long companyId,
        CancellationToken ct
    ) =>
        await db
            .Users.AsNoTracking()
            .Where(u => u.CompanyId == companyId && u.Role == UserRole.Technician)
            .OrderBy(u => u.FullName)
            .Select(u => new Response(u.Gid, u.FullName, u.Email, u.IsActive && !u.IsLocked))
            .ToListAsync(ct);
}
