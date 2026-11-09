using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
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
        [Description(RequestFilters.SearchDescription), MaxLength(100)] string? search,
        [Description(RequestFilters.StatusDescription)] MaintenanceStatus? status,
        [Description(RequestFilters.PriorityDescription)] MaintenancePriority? priority,
        [Description(RequestFilters.FromDescription)] DateOnly? from,
        [Description(RequestFilters.ToDescription)] DateOnly? to,
        [Description(RequestFilters.SortDescription)] RequestSort? sort,
        [Description(PageQuery.PageDescription), Range(1, PageQuery.MaxPage)] int? page,
        [Description(PageQuery.PageSizeDescription), Range(1, PageQuery.MaxPageSize)] int? pageSize,
        CurrentUser user,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var actor = await db.GetActorAsync(user, ct);

        var requests = db.AssignedTo(actor.UserId).Filter(db, search, status, priority, from, to);

        var result = await (
            from r in requests.Sort(sort)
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
            )
        ).ToPageAsync(PageQuery.Of(page, pageSize), ct);

        return TypedResults.Ok(result);
    }
}
