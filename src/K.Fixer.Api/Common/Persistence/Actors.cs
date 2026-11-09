using K.Fixer.Api.Common.Auth;
using K.Fixer.Persistence;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Common.Persistence;

/// <summary>The signed-in company user as the database knows them.</summary>
internal sealed record Actor(long UserId, long CompanyId);

internal static class Actors
{
    /// <summary>
    /// Loads the user behind the token. An account deleted, deactivated or locked after the token was issued
    /// gets 401 here, so a disabled user does not keep working until the token expires.
    /// </summary>
    public static async Task<Actor> GetActorAsync(
        this AppDbContext db,
        CurrentUser user,
        CancellationToken ct
    ) =>
        await db
            .Users.AsNoTracking()
            .Where(u => u.Gid == user.UserId && u.IsActive && !u.IsLocked)
            .Select(u => new Actor(u.Id, u.CompanyId))
            .SingleOrDefaultAsync(ct)
        ?? throw new UnauthenticatedException();
}
