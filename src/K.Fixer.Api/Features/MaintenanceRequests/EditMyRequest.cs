using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Handlers;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.MaintenanceRequests;

public static class EditMyRequest
{
    // PUT /api/v1/my/maintenance-requests/{requestId}
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapPut(ApiEndpoints.MyRequests.Edit, Endpoint)
            .WithName("Edit my maintenance request")
            .WithSummary("Change the title and description of a request I reported")
            .WithDescription(
                "Only while the request is New; afterwards 409 (maintenance-request.invalid-status)."
            )
            .ProducesStandardErrors()
            .ProducesConflict();

    private static async Task<Results<Ok<ResidentRequestResponse>, NotFound>> Endpoint(
        Guid requestId,
        ReportRequest.Request request,
        CurrentUser user,
        Handler handler,
        CancellationToken ct
    ) =>
        await handler.Handle(user, requestId, request, ct) is { } edited
            ? TypedResults.Ok(edited)
            : TypedResults.NotFound();

    internal sealed class Handler(AppDbContext db, TimeProvider clock) : IHandler
    {
        public async Task<ResidentRequestResponse?> Handle(
            CurrentUser user,
            Guid requestId,
            ReportRequest.Request request,
            CancellationToken ct
        )
        {
            var actor = await db.GetActorAsync(user, ct);
            var maintenanceRequest = await db.ReportedBy(actor.UserId)
                .SingleOrDefaultAsync(r => r.Gid == requestId, ct);
            if (maintenanceRequest is null)
                return null;

            maintenanceRequest.Edit(
                actor.UserId,
                request.Title,
                request.Description,
                clock.GetUtcNow()
            );
            await db.SaveChangesAsync(ct);

            return await db
                .MaintenanceRequests.Where(r => r.Id == maintenanceRequest.Id)
                .ToResidentResponses(db)
                .SingleAsync(ct);
        }
    }
}
