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

public static class GetMyRequests
{
    // GET /api/v1/my/maintenance-requests
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.MyRequests.List, Endpoint)
            .WithName("Get my maintenance requests")
            .WithSummary("Get a page of the requests I reported")
            .WithDescription(
                "Newest first unless sort says otherwise, from every building the resident has lived in."
            )
            .ProducesStandardErrors();

    private static async Task<Ok<PageResponse<ResidentRequestResponse>>> Endpoint(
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

        var requests = db.ReportedBy(actor.UserId)
            .Filter(db, search, status, priority, from, to)
            .Sort(sort);

        var result = await ResidentRequestResponse
            .Project(requests, db)
            .ToPageAsync(PageQuery.Of(page, pageSize), ct);

        return TypedResults.Ok(result);
    }
}
