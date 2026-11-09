using K.Fixer.Domain.Maintenance;
using K.Fixer.Persistence;

namespace K.Fixer.Api.Features.MaintenanceRequests;

/// <summary>What each role may see. A request outside the scope is answered with 404, as if it did not exist.</summary>
internal static class MaintenanceRequestScopes
{
    public static IQueryable<MaintenanceRequest> OfCompany(this AppDbContext db, long companyId) =>
        db.MaintenanceRequests.Where(r =>
            db.Buildings.Any(b => b.Id == r.BuildingId && b.CompanyId == companyId)
        );

    public static IQueryable<MaintenanceRequest> ReportedBy(
        this AppDbContext db,
        long residentId
    ) => db.MaintenanceRequests.Where(r => r.ReportedById == residentId);

    public static IQueryable<MaintenanceRequest> AssignedTo(
        this AppDbContext db,
        long technicianId
    ) => db.MaintenanceRequests.Where(r => r.AssignedToId == technicianId);
}
