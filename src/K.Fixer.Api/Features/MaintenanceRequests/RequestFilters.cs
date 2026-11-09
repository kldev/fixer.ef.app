using K.Fixer.Api.Common.Persistence;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Persistence;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.MaintenanceRequests;

/// <summary>Order of a request list; <see cref="Newest"/> when left out.</summary>
public enum RequestSort
{
    /// <summary>Reported most recently first.</summary>
    Newest = 1,

    /// <summary>Reported longest ago first.</summary>
    Oldest,

    /// <summary>Urgent first, then the newest.</summary>
    Priority,

    /// <summary>Changed most recently first (a status move, an edit, a new priority).</summary>
    RecentlyChanged,
}

/// <summary>
/// Filters the three request lists share (company, resident, technician). Endpoints take them as plain query
/// parameters (see PageQuery for why not [AsParameters]) and pass them here.
/// </summary>
internal static class RequestFilters
{
    public const string SearchDescription =
        "Part of the title, description, building name or address, reporter's or technician's name; case-insensitive.";
    public const string StatusDescription = "Only requests in this status.";
    public const string PriorityDescription = "Only requests with this priority.";
    public const string FromDescription = "Only requests reported on this day (UTC) or later.";
    public const string ToDescription = "Only requests reported on this day (UTC) or earlier.";
    public const string SortDescription = "Order of the list; Newest when left out.";

    public static IQueryable<MaintenanceRequest> Filter(
        this IQueryable<MaintenanceRequest> requests,
        AppDbContext db,
        string? search,
        MaintenanceStatus? status,
        MaintenancePriority? priority,
        DateOnly? from,
        DateOnly? to
    )
    {
        if (status is { } s)
            requests = requests.Where(r => r.Status == s);
        if (priority is { } p)
            requests = requests.Where(r => r.Priority == p);
        if (from is { } start)
        {
            var since = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            requests = requests.Where(r => r.CreatedAt >= since);
        }
        if (to is { } end)
        {
            var before = new DateTimeOffset(
                end.AddDays(1).ToDateTime(TimeOnly.MinValue),
                TimeSpan.Zero
            );
            requests = requests.Where(r => r.CreatedAt < before);
        }
        if (Search.ContainsPattern(search) is { } pattern)
            requests = requests.Where(r =>
                EF.Functions.ILike(r.Title, pattern)
                || EF.Functions.ILike(r.Description, pattern)
                || db.Buildings.Any(b =>
                    b.Id == r.BuildingId
                    && (
                        EF.Functions.ILike(b.Name, pattern)
                        || EF.Functions.ILike(b.Address, pattern)
                    )
                )
                || db.Users.Any(u =>
                    (u.Id == r.ReportedById || u.Id == r.AssignedToId)
                    && EF.Functions.ILike(u.FullName, pattern)
                )
            );

        return requests;
    }

    public static IOrderedQueryable<MaintenanceRequest> Sort(
        this IQueryable<MaintenanceRequest> requests,
        RequestSort? sort
    ) =>
        sort switch
        {
            RequestSort.Oldest => requests.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id),
            RequestSort.Priority => requests
                .OrderByDescending(r => r.Priority)
                .ThenByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id),
            RequestSort.RecentlyChanged => requests
                .OrderByDescending(r => r.ModifiedAt ?? r.CreatedAt)
                .ThenByDescending(r => r.Id),
            _ => requests.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id),
        };
}
