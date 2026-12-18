using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace K.Fixer.Api.Common.Auth;

internal sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

internal sealed class AccessTokenIssuer(IOptions<JwtOptions> options, TimeProvider clock)
{
    private readonly JsonWebTokenHandler _handler = new();

    public AccessToken Issue(CurrentUser user)
    {
        var jwt = options.Value;
        var now = clock.GetUtcNow();
        var expiresAt = now.Add(jwt.TokenLifetime);

        var claims = new Dictionary<string, object>
        {
            [AppClaims.Subject] = user.UserId.ToString(),
            [AppClaims.Role] = user.Role.ToString(),
            [AppClaims.Name] = user.FullName,
        };
        if (user.Email is { } email)
            claims[AppClaims.Email] = email;
        if (user.CompanyId is { } companyId)
            claims[AppClaims.CompanyId] = companyId.ToString();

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
