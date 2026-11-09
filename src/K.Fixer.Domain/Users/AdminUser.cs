namespace K.Fixer.Domain.Users;

/// <summary>Platform operator. Logs in with a user name (no e-mail) and manages companies and their buildings.</summary>
public sealed class AdminUser
{
    public long Id { get; private set; }
    public Guid Gid { get; private set; } = Guid.CreateVersion7();
    public string UserName { get; private set; } = "";
    public string PasswordHash { get; private set; } = "";
    public string FullName { get; private set; } = "";

    private AdminUser() { } // EF Core

    public static AdminUser Create(
        string userName,
        string passwordHash,
        string fullName,
        Guid? gid = null
    ) =>
        new()
        {
            Gid = gid ?? Guid.CreateVersion7(),
            UserName = userName,
            PasswordHash = passwordHash,
            FullName = fullName,
        };
}
