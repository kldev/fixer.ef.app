using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.MaintenanceRequests;

/// <summary>
/// Company admin's moves without a body: cancel, close (accept the work) and reopen (send it back).
/// One slice: they differ only in the aggregate method they call.
/// </summary>
public static class CompanyRequestActions
{
    internal static void Map(RouteGroupBuilder group)
    {
        // POST /api/v1/my-company/maintenance-requests/{requestId}/cancel
        group
            .MapPost(
                ApiEndpoints.MyCompany.Cancel,
                (
                    Guid requestId,
                    CurrentUser user,
                    AppDbContext db,
                    TimeProvider clock,
                    CancellationToken ct
                ) => Apply(requestId, user, db, clock, (r, actor, now) => r.Cancel(actor, now), ct)
            )
            .WithName("Cancel maintenance request")
            .WithSummary("Cancel a request")
            .WithDescription("Any time before it is Closed or Cancelled (then 409).")
            .ProducesStandardErrors()
            .ProducesConflict();

        // POST /api/v1/my-company/maintenance-requests/{requestId}/close
        group
            .MapPost(
                ApiEndpoints.MyCompany.Close,
                (
                    Guid requestId,
                    CurrentUser user,
                    AppDbContext db,
                    TimeProvider clock,
                    CancellationToken ct
                ) => Apply(requestId, user, db, clock, (r, actor, now) => r.Close(actor, now), ct)
            )
            .WithName("Close maintenance request")
            .WithSummary("Accept the work and close a request")
            .WithDescription("Only a Completed request (otherwise 409).")
            .ProducesStandardErrors()
            .ProducesConflict();

        // POST /api/v1/my-company/maintenance-requests/{requestId}/reopen
        group
            .MapPost(
                ApiEndpoints.MyCompany.Reopen,
                (
                    Guid requestId,
                    CurrentUser user,
                    AppDbContext db,
                    TimeProvider clock,
                    CancellationToken ct
                ) => Apply(requestId, user, db, clock, (r, actor, now) => r.Reopen(actor, now), ct)
            )
            .WithName("Reopen maintenance request")
            .WithSummary("Send a completed request back to the technician")
            .WithDescription(
                "Only a Completed request (otherwise 409). The same technician starts it again."
            )
            .ProducesStandardErrors()
            .ProducesConflict();
    }

    private static async Task<Results<NoContent, NotFound>> Apply(
        Guid requestId,
        CurrentUser user,
        AppDbContext db,
        TimeProvider clock,
        Action<MaintenanceRequest, long, DateTimeOffset> action,
        CancellationToken ct
    )
    {
        var actor = await db.GetActorAsync(user, ct);

        var request = await db.OfCompany(actor.CompanyId)
            .SingleOrDefaultAsync(r => r.Gid == requestId, ct);
        if (request is null)
            return TypedResults.NotFound();

        action(request, actor.UserId, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
