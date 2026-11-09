using System.ComponentModel;
using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.MaintenanceRequests;

public static class ChangePriority
{
    public sealed record Request(
        [property: Description("Low, Medium, High or Urgent.")] MaintenancePriority Priority
    );

    // PUT /api/v1/my-company/maintenance-requests/{requestId}/priority
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapPut(ApiEndpoints.MyCompany.Priority, Endpoint)
            .WithName("Change maintenance request priority")
            .WithSummary("Change the priority of a request")
            .WithDescription("Any time before the request is Closed or Cancelled (then 409).")
            .ProducesStandardErrors()
            .ProducesConflict();

    private static async Task<Results<NoContent, NotFound>> Endpoint(
        Guid requestId,
        Request request,
        CurrentUser user,
        AppDbContext db,
        TimeProvider clock,
        CancellationToken ct
    )
    {
        var actor = await db.GetActorAsync(user, ct);

        var maintenanceRequest = await db.OfCompany(actor.CompanyId)
            .SingleOrDefaultAsync(r => r.Gid == requestId, ct);
        if (maintenanceRequest is null)
            return TypedResults.NotFound();

        maintenanceRequest.ChangePriority(request.Priority, actor.UserId, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
