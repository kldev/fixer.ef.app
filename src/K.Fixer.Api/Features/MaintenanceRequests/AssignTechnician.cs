using System.ComponentModel;
using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Domain.Users;
using K.Fixer.Persistence;
using K.Fixer.Persistence.Queries;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.MaintenanceRequests;

public static class AssignTechnician
{
    public sealed record Request(
        [property: Description("An active technician of the same company.")] Guid TechnicianId
    );

    // PUT /api/v1/my-company/maintenance-requests/{requestId}/assignment
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapPut(ApiEndpoints.MyCompany.Assignment, Endpoint)
            .WithName("Assign technician")
            .WithSummary("Assign a technician to a request")
            .WithDescription(
                "Moves a New request to Assigned. A technician who is not an active technician of the company is a "
                    + "validation error on TechnicianId; a request in another status is 409."
            )
            .ProducesStandardErrors()
            .ProducesConflict();

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> Endpoint(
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

        var technicianId = await db
            .Users.WhoCanSignIn()
            .Where(u =>
                u.Gid == request.TechnicianId
                && u.CompanyId == actor.CompanyId
                && u.Role == UserRole.Technician
            )
            .Select(u => (long?)u.Id)
            .SingleOrDefaultAsync(ct);

        if (technicianId is not { } technician)
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    [nameof(Request.TechnicianId)] =
                    [
                        "No active technician with this id works for your company.",
                    ],
                }
            );

        maintenanceRequest.AssignTo(technician, actor.UserId, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
