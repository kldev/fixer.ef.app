using System.Text;
using K.Fixer.Domain.Users;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace K.Fixer.Api.Common.Auth;

internal sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

internal sealed class AccessTokenIssuer(IOptions<JwtOptions> options, TimeProvider clock)
{
    private readonly JsonWebTokenHandler _handler = new();

    public AccessToken Issue(
        Guid userId,
        UserRole role,
        string fullName,
        string? email,
        Guid? companyId
    )
    {
        var jwt = options.Value;
        var now = clock.GetUtcNow();
        var expiresAt = now.Add(jwt.TokenLifetime);

        var claims = new Dictionary<string, object>
        {
            [AppClaims.Subject] = userId.ToString(),
            [AppClaims.Role] = role.ToString(),
            [AppClaims.Name] = fullName,
        };
        if (email is not null)
            claims[AppClaims.Email] = email;
        if (companyId is { } company)
            claims[AppClaims.CompanyId] = company.ToString();

        var token = _handler.CreateToken(
            new SecurityTokenDescriptor
            {
                Issuer = jwt.Issuer,
                Audience = jwt.Audience,
                Claims = claims,
                IssuedAt = now.UtcDateTime,
                NotBefore = now.UtcDateTime,
                Expires = expiresAt.UtcDateTime,
                SigningCredentials = new SigningCredentials(
                    SigningKey(jwt),
                    SecurityAlgorithms.HmacSha256
                ),
            }
        );

        return new AccessToken(token, expiresAt);
    }

    public static SymmetricSecurityKey SigningKey(JwtOptions jwt) =>
        new(Encoding.UTF8.GetBytes(jwt.Key));
}
