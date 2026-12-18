using K.Fixer.Domain.Maintenance;
using K.Fixer.Persistence;

namespace K.Fixer.Api.Features.MaintenanceRequests;

/// <summary>What each role may see. A request outside the scope is answered with 404, as if it did not exist.</summary>
internal static class MaintenanceRequestScopes
{
    extension(AppDbContext db)
    {
        public IQueryable<MaintenanceRequest> OfCompany(long companyId) =>
            db.MaintenanceRequests.Where(r =>
                db.Buildings.Any(b => b.Id == r.BuildingId && b.CompanyId == companyId)
            );

        public IQueryable<MaintenanceRequest> ReportedBy(long residentId) =>
            db.MaintenanceRequests.Where(r => r.ReportedById == residentId);

        public IQueryable<MaintenanceRequest> AssignedTo(long technicianId) =>
            db.MaintenanceRequests.Where(r => r.AssignedToId == technicianId);
    }
}
