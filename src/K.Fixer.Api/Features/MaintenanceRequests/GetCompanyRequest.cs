using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.MaintenanceRequests;

public static class GetCompanyRequest
{
    public sealed record Person(Guid UserId, string FullName);

    public sealed record StatusChange(
        MaintenanceStatus OldStatus,
        MaintenanceStatus NewStatus,
        DateTimeOffset ChangedAt,
        string? ChangedBy
    );

    public sealed record Response(
        Guid RequestId,
        string Title,
        string Description,
        MaintenanceStatus Status,
        MaintenancePriority Priority,
        Guid BuildingId,
        string BuildingName,
        Person ReportedBy,
        Person? AssignedTo,
        string? ResolutionNote,
        DateTimeOffset CreatedAt,
        DateTimeOffset? StartedAt,
        DateTimeOffset? CompletedAt,
        IReadOnlyList<StatusChange> History
    );

    // GET /api/v1/my-company/maintenance-requests/{requestId}
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.MyCompany.Request, Endpoint)
            .WithName("Get company maintenance request")
            .WithSummary("Get a request from my company's buildings with its status history")
            .WithDescription("History is oldest first.")
            .ProducesStandardErrors();

    private static async Task<Results<Ok<Response>, NotFound>> Endpoint(
        Guid requestId,
        CurrentUser user,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var actor = await db.GetActorAsync(user, ct);

        var response = await (
            from r in db.OfCompany(actor.CompanyId)
            where r.Gid == requestId
            join b in db.Buildings on r.BuildingId equals b.Id
            join reporter in db.Users on r.ReportedById equals reporter.Id
            select new Response(
                r.Gid,
                r.Title,
                r.Description,
                r.Status,
                r.Priority,
                b.Gid,
                b.Name,
                new Person(reporter.Gid, reporter.FullName),
                db.Users.Where(u => u.Id == r.AssignedToId)
                    .Select(u => new Person(u.Gid, u.FullName))
                    .FirstOrDefault(),
                r.ResolutionNote,
                r.CreatedAt,
                r.StartedAt,
                r.CompletedAt,
                r.StatusChanges.OrderBy(c => c.ChangedAt)
                    .ThenBy(c => c.Id)
                    .Select(c => new StatusChange(
                        c.OldStatus,
                        c.NewStatus,
                        c.ChangedAt,
                        db.Users.Where(u => u.Id == c.CreatedByUserId)
                            .Select(u => u.FullName)
                            .FirstOrDefault()
                    ))
                    .ToList()
            )
        )
            .AsSplitQuery()
            .SingleOrDefaultAsync(ct);

        return response is null ? TypedResults.NotFound() : TypedResults.Ok(response);
    }
}
