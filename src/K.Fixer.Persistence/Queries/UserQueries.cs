using K.Fixer.Domain.Users;

namespace K.Fixer.Persistence.Queries;

public static class UserQueries
{
    extension(IQueryable<User> users)
    {
        /// <summary><see cref="User.CanSignIn"/> as SQL: active and not locked.</summary>
        public IQueryable<User> WhoCanSignIn() => users.Where(u => u.IsActive && !u.IsLocked);
    }
}
