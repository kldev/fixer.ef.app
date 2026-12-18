using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.MaintenanceRequests;

public static class CancelRequest
{
    // POST /api/v1/my-company/maintenance-requests/{requestId}/cancel
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapPost(ApiEndpoints.MyCompany.Cancel, Endpoint)
            .WithName("Cancel maintenance request")
            .WithSummary("Cancel a request")
            .WithDescription("Any time before it is Closed or Cancelled (then 409).")
            .ProducesStandardErrors()
            .ProducesConflict();

    private static async Task<Results<NoContent, NotFound>> Endpoint(
        Guid requestId,
        CurrentUser user,
        AppDbContext db,
        TimeProvider clock,
        CancellationToken ct
    )
    {
        var actor = await db.GetActorAsync(user, ct);

        var request = await db.OfCompany(actor.CompanyId)
            .SingleOrDefaultAsync(r => r.Gid == requestId, ct);
        if (request is null)
            return TypedResults.NotFound();

        request.Cancel(actor.UserId, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
