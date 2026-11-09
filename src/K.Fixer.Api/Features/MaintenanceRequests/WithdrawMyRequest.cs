using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.MaintenanceRequests;

public static class WithdrawMyRequest
{
    // POST /api/v1/my/maintenance-requests/{requestId}/withdraw
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapPost(ApiEndpoints.MyRequests.Withdraw, Endpoint)
            .WithName("Withdraw my maintenance request")
            .WithSummary("Withdraw a request I reported")
            .WithDescription(
                "Cancels the request while it is still New. Once the company has assigned it, only the company can cancel it."
            )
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
        var request = await db.ReportedBy(actor.UserId)
            .SingleOrDefaultAsync(r => r.Gid == requestId, ct);
        if (request is null)
            return TypedResults.NotFound();

        request.Withdraw(actor.UserId, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
