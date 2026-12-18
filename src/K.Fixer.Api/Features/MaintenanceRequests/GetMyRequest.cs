using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.MaintenanceRequests;

public static class GetMyRequest
{
    // GET /api/v1/my/maintenance-requests/{requestId}
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.MyRequests.Get, Endpoint)
            .WithName("Get my maintenance request")
            .WithSummary("Get a request I reported")
            .ProducesStandardErrors();

    private static async Task<Results<Ok<ResidentRequestResponse>, NotFound>> Endpoint(
        Guid requestId,
        CurrentUser user,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var actor = await db.GetActorAsync(user, ct);
        var request = await db.ReportedBy(actor.UserId)
            .Where(r => r.Gid == requestId)
            .ToResidentResponses(db)
            .SingleOrDefaultAsync(ct);

        return request is null ? TypedResults.NotFound() : TypedResults.Ok(request);
    }
}
