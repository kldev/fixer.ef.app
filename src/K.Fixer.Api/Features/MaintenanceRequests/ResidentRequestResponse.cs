using K.Fixer.Domain.Maintenance;
using K.Fixer.Persistence;

namespace K.Fixer.Api.Features.MaintenanceRequests;

/// <summary>A request as the resident who reported it sees it.</summary>
public sealed record ResidentRequestResponse(
    Guid RequestId,
    string Title,
    string Description,
    MaintenanceStatus Status,
    MaintenancePriority Priority,
    string BuildingName,
    string? ResolutionNote,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt
);

internal static class ResidentRequestQueries
{
    extension(IQueryable<MaintenanceRequest> requests)
    {
        public IQueryable<ResidentRequestResponse> ToResidentResponses(AppDbContext db) =>
            from r in requests
            join b in db.Buildings on r.BuildingId equals b.Id
            select new ResidentRequestResponse(
                r.Gid,
                r.Title,
                r.Description,
                r.Status,
                r.Priority,
                b.Name,
                r.ResolutionNote,
                r.CreatedAt,
                r.CompletedAt
            );
    }
}
