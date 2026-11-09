namespace K.Fixer.Api.Common.Auth;

/// <summary>Claim names in the access token. Short JWT names: the API reads them as they are (no inbound mapping).</summary>
internal static class AppClaims
{
    public const string Subject = "sub";
    public const string Name = "name";
    public const string Email = "email";
    public const string Role = "role";
    public const string CompanyId = "company_id";
}
