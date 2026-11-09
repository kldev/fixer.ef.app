using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Handlers;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.Buildings;

public static class UpdateBuilding
{
    // PUT /api/v1/companies/{companyId}/buildings/{buildingId}
    internal static void MapForPlatform(RouteGroupBuilder group) =>
        group
            .MapPut(ApiEndpoints.Companies.Building, PlatformEndpoint)
            .WithName("Update company building")
            .WithSummary("Change a company building's name and address")
            .ProducesStandardErrors()
            .ProducesConflict();

    // PUT /api/v1/my-company/buildings/{buildingId}
    internal static void MapForCompanyAdmin(RouteGroupBuilder group) =>
        group
            .MapPut(ApiEndpoints.MyCompany.Building, CompanyAdminEndpoint)
            .WithName("Update my company building")
            .WithSummary("Change my company building's name and address")
            .WithDescription("A building of another company is 404, as if it did not exist.")
            .ProducesStandardErrors()
            .ProducesConflict();

    private static async Task<Results<Ok<BuildingResponse>, NotFound>> PlatformEndpoint(
        Guid companyId,
        Guid buildingId,
        BuildingRequest request,
        Handler handler,
        AppDbContext db,
        CancellationToken ct
    ) =>
        await db.FindCompanyIdAsync(companyId, ct) is { } id
        && await handler.Handle(id, buildingId, request, actorUserId: null, ct) is { } building
            ? TypedResults.Ok(building)
            : TypedResults.NotFound();

    private static async Task<Results<Ok<BuildingResponse>, NotFound>> CompanyAdminEndpoint(
        Guid buildingId,
        BuildingRequest request,
        CurrentUser user,
        Handler handler,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var actor = await db.GetActorAsync(user, ct);
        return
            await handler.Handle(actor.CompanyId, buildingId, request, actor.UserId, ct)
                is { } building
            ? TypedResults.Ok(building)
            : TypedResults.NotFound();
    }

    internal sealed class Handler(AppDbContext db, TimeProvider clock) : IHandler
    {
        public async Task<BuildingResponse?> Handle(
            long companyId,
            Guid buildingId,
            BuildingRequest request,
            long? actorUserId,
            CancellationToken ct
        )
        {
            var building = await db.Buildings.SingleOrDefaultAsync(
                b => b.Gid == buildingId && b.CompanyId == companyId,
                ct
            );
            if (building is null)
                return null;

            await db.EnsureNameFreeAsync(companyId, request.Name, building.Id, ct);

            building.ChangeDetails(request.Name, request.Address, clock.GetUtcNow(), actorUserId);
            await db.SaveChangesAsync(ct);

            return BuildingResponse.From(building);
        }
    }
}
