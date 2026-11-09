using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Handlers;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Domain;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.MaintenanceRequests;

public static class ReportRequest
{
    public sealed record Request(
        [property: Description("Short summary, e.g. \"Leaking tap in the kitchen\".")]
        [Required, MaxLength(MaintenanceRequest.TitleMaxLength)]
            string Title,
        [property: Description("What is wrong and where.")]
        [Required, MaxLength(MaintenanceRequest.DescriptionMaxLength)]
            string Description
    );

    // POST /api/v1/my/maintenance-requests
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapPost(ApiEndpoints.MyRequests.Report, Endpoint)
            .WithName("Report maintenance request")
            .WithSummary("Report a problem in my building")
            .WithDescription(
                "The request is filed for the building the resident lives in today, as New with Low priority. "
                    + "A resident without a current building gets 409 (resident.no-building)."
            )
            .ProducesStandardErrors()
            .ProducesConflict();

    private static async Task<Created<ResidentRequestResponse>> Endpoint(
        Request request,
        CurrentUser user,
        Handler handler,
        CancellationToken ct
    )
    {
        var created = await handler.Handle(user, request, ct);
        return TypedResults.Created(ApiEndpoints.MyRequests.ById(created.RequestId), created);
    }

    internal sealed class Handler(AppDbContext db, TimeProvider clock) : IHandler
    {
        public async Task<ResidentRequestResponse> Handle(
            CurrentUser user,
            Request request,
            CancellationToken ct
        )
        {
            var actor = await db.GetActorAsync(user, ct);
            var now = clock.GetUtcNow();

            var resident = await db
                .Users.Include(u => u.BuildingAssignments)
                .SingleAsync(u => u.Id == actor.UserId, ct);

            var buildingId =
                resident.CurrentBuildingId(now)
                ?? throw new DomainException(
                    "resident.no-building",
                    "You are not assigned to a building at the moment, so there is nowhere to file the request."
                );

            var maintenanceRequest = MaintenanceRequest.Report(
                buildingId,
                resident.Id,
                request.Title,
                request.Description,
                now
            );
            db.MaintenanceRequests.Add(maintenanceRequest);
            await db.SaveChangesAsync(ct);

            return await ResidentRequestResponse
                .Project(db.MaintenanceRequests.Where(r => r.Id == maintenanceRequest.Id), db)
                .SingleAsync(ct);
        }
    }
}
