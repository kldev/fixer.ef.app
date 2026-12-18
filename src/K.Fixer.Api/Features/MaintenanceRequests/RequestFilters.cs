using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using K.Fixer.Api.Common.Persistence;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.MaintenanceRequests;

/// <summary>Order of a request list; <see cref="Newest"/> when left out.</summary>
public enum RequestSort
{
    /// <summary>Reported most recently first.</summary>
    Newest = 1,

    /// <summary>Reported longest ago first.</summary>
    Oldest,

    /// <summary>Urgent first, then High, Medium and Low; the newest first within a priority.</summary>
    Priority,

    /// <summary>Changed most recently first (a status move, an edit, a new priority).</summary>
    RecentlyChanged,
}

/// <summary>
/// Filters and order the three request lists share (company, resident, technician): an [AsParameters] parameter of
/// their endpoints.
/// </summary>
public sealed record RequestQuery(
    [FromQuery(Name = "search")]
    [Description(
        "Part of the title, description, building name or address, reporter's or technician's name; case-insensitive."
    )]
    [MaxLength(100)]
        string? Search,
    [FromQuery(Name = "status")]
    [Description("Only requests in this status.")]
        MaintenanceStatus? Status,
    [FromQuery(Name = "priority")]
    [Description("Only requests with this priority.")]
        MaintenancePriority? Priority,
    [FromQuery(Name = "from")]
    [Description("Only requests reported on this day (UTC) or later.")]
        DateOnly? From,
    [FromQuery(Name = "to")]
    [Description("Only requests reported on this day (UTC) or earlier.")]
        DateOnly? To,
    [FromQuery(Name = "sort")]
    [Description("Order of the list; Newest when left out.")]
        RequestSort? Sort
);

internal static class RequestFilters
{
    extension(IQueryable<MaintenanceRequest> requests)
    {
        /// <summary>The given filters, combined with AND; one that is null does not narrow the list.</summary>
        public IQueryable<MaintenanceRequest> Filter(AppDbContext db, RequestQuery query) =>
            requests
                .WhereIf(query.Status is not null, r => r.Status == query.Status)
                .WhereIf(query.Priority is not null, r => r.Priority == query.Priority)
                .ReportedBetween(query.From, query.To)
                .Matching(db, query.Search);

        /// <summary>Both days included, in UTC.</summary>
        private IQueryable<MaintenanceRequest> ReportedBetween(DateOnly? from, DateOnly? to)
        {
            var since = from is { } first ? StartOf(first) : default;
            // The last day there is has no day after it - and nothing to cut off either.
            var before =
                to is { } last && last < DateOnly.MaxValue
                    ? StartOf(last.AddDays(1))
                    : (DateTimeOffset?)null;

            return requests
                .WhereIf(from is not null, r => r.CreatedAt >= since)
                .WhereIf(before is not null, r => r.CreatedAt < before);
        }

        private IQueryable<MaintenanceRequest> Matching(AppDbContext db, string? search)
        {
            var pattern = Search.ContainsPattern(search);

            return requests.WhereIf(pattern is not null, r =>
                EF.Functions.ILike(r.Title, pattern!)
                || EF.Functions.ILike(r.Description, pattern!)
                || db.Buildings.Any(b =>
                    b.Id == r.BuildingId
                    && (
                        EF.Functions.ILike(b.Name, pattern!)
                        || EF.Functions.ILike(b.Address, pattern!)
                    )
                )
                || db.Users.Any(u =>
                    (u.Id == r.ReportedById || u.Id == r.AssignedToId)
                    && EF.Functions.ILike(u.FullName, pattern!)
                )
            );
        }

        public IQueryable<MaintenanceRequest> Sort(RequestSort? sort) =>
            sort switch
            {
                RequestSort.Oldest => requests.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id),
                RequestSort.Priority => requests
                    // Stored by name, so the column itself sorts alphabetically: Urgent, Medium, Low, High.
                    .OrderBy(r =>
                        r.Priority == MaintenancePriority.Urgent ? 0
                        : r.Priority == MaintenancePriority.High ? 1
                        : r.Priority == MaintenancePriority.Medium ? 2
                        : 3
                    )
                    .ThenByDescending(r => r.CreatedAt)
                    .ThenByDescending(r => r.Id),
                RequestSort.RecentlyChanged => requests
                    .OrderByDescending(r => r.ModifiedAt ?? r.CreatedAt)
                    .ThenByDescending(r => r.Id),
                _ => requests.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id),
            };
    }

    private static DateTimeOffset StartOf(DateOnly day) =>
        new(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
