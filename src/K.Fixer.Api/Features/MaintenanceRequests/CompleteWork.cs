using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.MaintenanceRequests;

public static class CompleteWork
{
    public sealed record Request(
        [property: Description("What was done; the company reads it before closing the request.")]
        [Required, MaxLength(MaintenanceRequest.ResolutionNoteMaxLength)]
            string ResolutionNote
    );

    // POST /api/v1/my/assigned-requests/{requestId}/complete
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapPost(ApiEndpoints.MyTasks.Complete, Endpoint)
            .WithName("Complete work on request")
            .WithSummary("Report the work on a request as done")
            .WithDescription(
                "InProgress → Completed; the company admin then closes or reopens it. Any other status is 409."
            )
            .ProducesStandardErrors()
            .ProducesConflict();

    private static async Task<Results<NoContent, NotFound>> Endpoint(
        Guid requestId,
        Request body,
        CurrentUser user,
        AppDbContext db,
        TimeProvider clock,
        CancellationToken ct
    )
    {
        var actor = await db.GetActorAsync(user, ct);

        var request = await db.AssignedTo(actor.UserId)
            .SingleOrDefaultAsync(r => r.Gid == requestId, ct);
        if (request is null)
            return TypedResults.NotFound();

        request.Complete(actor.UserId, body.ResolutionNote, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
