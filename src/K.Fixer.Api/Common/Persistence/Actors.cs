using K.Fixer.Api.Common.Auth;
using K.Fixer.Persistence;
using K.Fixer.Persistence.Queries;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Common.Persistence;

/// <summary>The signed-in company user as the database knows them.</summary>
internal sealed record Actor(long UserId, long CompanyId);

internal static class Actors
{
    extension(AppDbContext db)
    {
        /// <summary>
        /// Loads the user behind the token. An account deleted, deactivated or locked after the token was issued
        /// gets 401 here, so a disabled user does not keep working until the token expires.
        /// </summary>
        public async Task<Actor> GetActorAsync(CurrentUser user, CancellationToken ct) =>
            await db
                .Users.WhoCanSignIn()
                .Where(u => u.Gid == user.UserId)
                .Select(u => new Actor(u.Id, u.CompanyId))
                .SingleOrDefaultAsync(ct)
            ?? throw new UnauthenticatedException();
    }
}
