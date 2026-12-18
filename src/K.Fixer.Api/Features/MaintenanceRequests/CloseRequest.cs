using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.MaintenanceRequests;

public static class CloseRequest
{
    // POST /api/v1/my-company/maintenance-requests/{requestId}/close
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapPost(ApiEndpoints.MyCompany.Close, Endpoint)
            .WithName("Close maintenance request")
            .WithSummary("Accept the work and close a request")
            .WithDescription("Only a Completed request (otherwise 409).")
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

        request.Close(actor.UserId, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
