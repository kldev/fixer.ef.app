using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Paging;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;

namespace K.Fixer.Api.Features.MaintenanceRequests;

public static class GetAssignedRequests
{
    public sealed record Response(
        Guid RequestId,
        string Title,
        string Description,
        MaintenanceStatus Status,
        MaintenancePriority Priority,
        string BuildingName,
        string BuildingAddress,
        DateTimeOffset CreatedAt,
        DateTimeOffset? StartedAt,
        DateTimeOffset? CompletedAt
    );

    // GET /api/v1/my/assigned-requests
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.MyTasks.List, Endpoint)
            .WithName("Get my assigned requests")
            .WithSummary("Get a page of requests assigned to me")
            .WithDescription("Newest first unless sort says otherwise.")
            .ProducesStandardErrors();

    private static async Task<Ok<PageResponse<Response>>> Endpoint(
        [AsParameters] RequestQuery query,
        [AsParameters] PageQuery page,
        CurrentUser user,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var actor = await db.GetActorAsync(user, ct);

        var result = await db.AssignedTo(actor.UserId)
            .Filter(db, query)
            .Sort(query.Sort)
            .ToRows(db)
            .ToPageAsync(page, ct);

        return TypedResults.Ok(result);
    }

    extension(IQueryable<MaintenanceRequest> requests)
    {
        private IQueryable<Response> ToRows(AppDbContext db) =>
            from r in requests
            join b in db.Buildings on r.BuildingId equals b.Id
            select new Response(
                r.Gid,
                r.Title,
                r.Description,
                r.Status,
                r.Priority,
                b.Name,
                b.Address,
                r.CreatedAt,
                r.StartedAt,
                r.CompletedAt
            );
    }
}
