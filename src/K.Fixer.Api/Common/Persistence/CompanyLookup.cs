using K.Fixer.Persistence;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Common.Persistence;

internal static class CompanyLookup
{
    extension(AppDbContext db)
    {
        /// <summary>The database key of the company in a platform admin's route; null when there is no such company.</summary>
        public Task<long?> FindCompanyIdAsync(Guid companyId, CancellationToken ct) =>
            db
                .Companies.Where(c => c.Gid == companyId)
                .Select(c => (long?)c.Id)
                .SingleOrDefaultAsync(ct);
    }
}
