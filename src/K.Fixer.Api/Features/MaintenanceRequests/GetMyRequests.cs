using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;
using K.Fixer.Api.Common.Paging;
using K.Fixer.Api.Common.Persistence;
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
        [AsParameters] RequestQuery query,
        [AsParameters] PageQuery page,
        CurrentUser user,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var actor = await db.GetActorAsync(user, ct);

        var result = await db.ReportedBy(actor.UserId)
            .Filter(db, query)
            .Sort(query.Sort)
            .ToResidentResponses(db)
            .ToPageAsync(page, ct);

        return TypedResults.Ok(result);
    }
}
