namespace K.Fixer.Api.Common.Auth;

/// <summary>BCrypt checks with the same cost whether the account exists or not, so timing does not reveal e-mails.</summary>
internal sealed class PasswordVerifier
{
    // Hash of a random throw-away value, same work factor as real ones: checked when there is no account, then ignored.
    private static readonly string NoAccountHash = Hash(Guid.NewGuid().ToString());

    public bool Verify(string password, string? passwordHash)
    {
        var matches = BCrypt.Net.BCrypt.Verify(password, passwordHash ?? NoAccountHash);
        return passwordHash is not null && matches;
    }

    public static string Hash(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);
}
