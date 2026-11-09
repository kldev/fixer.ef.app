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

public static class GetCompanyRequests
{
    public sealed record Response(
        Guid RequestId,
        string Title,
        MaintenanceStatus Status,
        MaintenancePriority Priority,
        string BuildingName,
        string ReportedBy,
        string? AssignedTo,
        DateTimeOffset CreatedAt
    );

    // GET /api/v1/my-company/maintenance-requests
    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.MyCompany.Requests, Endpoint)
            .WithName("Get company maintenance requests")
            .WithSummary("Get a page of requests from my company's buildings")
            .WithDescription(
                "Newest first unless sort says otherwise. Filters combine with AND; an unknown building or technician "
                    + "gives an empty page."
            )
            .ProducesStandardErrors();

    private static async Task<Ok<PageResponse<Response>>> Endpoint(
        [Description(RequestFilters.SearchDescription), MaxLength(100)] string? search,
        [Description(RequestFilters.StatusDescription)] MaintenanceStatus? status,
        [Description(RequestFilters.PriorityDescription)] MaintenancePriority? priority,
        [Description("Only requests from this building of my company.")] Guid? buildingId,
        [Description("Only requests assigned to this technician.")] Guid? technicianId,
        [Description("true: only requests nobody is assigned to; false: only assigned ones.")]
            bool? unassigned,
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

        var requests = db.OfCompany(actor.CompanyId).Filter(db, search, status, priority, from, to);
        if (buildingId is { } building)
            requests = requests.Where(r =>
                db.Buildings.Any(b => b.Id == r.BuildingId && b.Gid == building)
            );
        if (technicianId is { } technician)
            requests = requests.Where(r =>
                db.Users.Any(u => u.Id == r.AssignedToId && u.Gid == technician)
            );
        if (unassigned is { } none)
            requests = requests.Where(r => (r.AssignedToId == null) == none);

        var result = await (
            from r in requests.Sort(sort)
            join b in db.Buildings on r.BuildingId equals b.Id
            join reporter in db.Users on r.ReportedById equals reporter.Id
            select new Response(
                r.Gid,
                r.Title,
                r.Status,
                r.Priority,
                b.Name,
                reporter.FullName,
                db.Users.Where(u => u.Id == r.AssignedToId)
                    .Select(u => u.FullName)
                    .FirstOrDefault(),
                r.CreatedAt
            )
        ).ToPageAsync(PageQuery.Of(page, pageSize), ct);

        return TypedResults.Ok(result);
    }
}
