using System.ComponentModel;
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
        [AsParameters] RequestQuery query,
        [Description("Only requests from this building of my company.")] Guid? buildingId,
        [Description("Only requests assigned to this technician.")] Guid? technicianId,
        [Description("true: only requests nobody is assigned to; false: only assigned ones.")]
            bool? unassigned,
        [AsParameters] PageQuery page,
        CurrentUser user,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var actor = await db.GetActorAsync(user, ct);

        var result = await db.OfCompany(actor.CompanyId)
            .Filter(db, query)
            .WhereIf(buildingId is not null, r =>
                db.Buildings.Any(b => b.Id == r.BuildingId && b.Gid == buildingId)
            )
            .WhereIf(technicianId is not null, r =>
                db.Users.Any(u => u.Id == r.AssignedToId && u.Gid == technicianId)
            )
            .WhereIf(unassigned is not null, r => (r.AssignedToId == null) == unassigned)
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
            );
    }
}
