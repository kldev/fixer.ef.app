using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Handlers;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Domain.Buildings;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;

namespace K.Fixer.Api.Features.Buildings;

public static class RegisterBuilding
{
    // POST /api/v1/companies/{companyId}/buildings
    internal static void MapForPlatform(RouteGroupBuilder group) =>
        group
            .MapPost(ApiEndpoints.Companies.Buildings, PlatformEndpoint)
            .WithName("Register company building")
            .WithSummary("Register a building of a company")
            .WithDescription("The name must be unique within the company (409).")
            .ProducesStandardErrors()
            .ProducesConflict();

    // POST /api/v1/my-company/buildings
    internal static void MapForCompanyAdmin(RouteGroupBuilder group) =>
        group
            .MapPost(ApiEndpoints.MyCompany.Buildings, CompanyAdminEndpoint)
            .WithName("Register my company building")
            .WithSummary("Register a building of my company")
            .WithDescription("The name must be unique within the company (409).")
            .ProducesStandardErrors()
            .ProducesConflict();

    private static async Task<Results<Created<BuildingResponse>, NotFound>> PlatformEndpoint(
        Guid companyId,
        BuildingRequest request,
        Handler handler,
        AppDbContext db,
        CancellationToken ct
    )
    {
        if (await db.FindCompanyIdAsync(companyId, ct) is not { } id)
            return TypedResults.NotFound();

        var building = await handler.Handle(id, request, ct);
        return TypedResults.Created(
            ApiEndpoints.Companies.BuildingOf(companyId, building.BuildingId),
            building
        );
    }

    private static async Task<Created<BuildingResponse>> CompanyAdminEndpoint(
        BuildingRequest request,
        CurrentUser user,
        Handler handler,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var actor = await db.GetActorAsync(user, ct);
        var building = await handler.Handle(actor.CompanyId, request, ct);
        return TypedResults.Created(
            ApiEndpoints.MyCompany.BuildingById(building.BuildingId),
            building
        );
    }

    internal sealed class Handler(AppDbContext db, TimeProvider clock) : IHandler
    {
        public async Task<BuildingResponse> Handle(
            long companyId,
            BuildingRequest request,
            CancellationToken ct
        )
        {
            await db.EnsureNameFreeAsync(companyId, request.Name, exceptBuildingId: null, ct);

            var building = Building.Register(
                companyId,
                request.Name,
                request.Address,
                clock.GetUtcNow()
            );
            db.Buildings.Add(building);
            await db.SaveChangesAsync(ct);

            return BuildingResponse.From(building);
        }
    }
}
