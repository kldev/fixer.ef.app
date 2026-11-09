using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace K.Fixer.Api.Common.Auth;

internal static class AuthSetup
{
    private static readonly TimeSpan Skew = TimeSpan.FromSeconds(30);

    public static IServiceCollection AddAppAuthentication(this IServiceCollection services)
    {
        services
            .AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<DemoSignInOptions>().BindConfiguration(DemoSignInOptions.SectionName);

        services.AddSingleton<AccessTokenIssuer>();
        services.AddSingleton<PasswordVerifier>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>, TimeProvider>(
                (bearer, jwt, clock) =>
                {
                    // Claims keep their JWT names (sub, role...) - AppClaims is the only list of them.
                    bearer.MapInboundClaims = false;
                    bearer.TimeProvider = clock;
                    bearer.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidIssuer = jwt.Value.Issuer,
                        ValidAudience = jwt.Value.Audience,
                        IssuerSigningKey = AccessTokenIssuer.SigningKey(jwt.Value),
                        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                        NameClaimType = AppClaims.Name,
                        RoleClaimType = AppClaims.Role,
                        ClockSkew = Skew,
                        // The default check reads DateTime.UtcNow; the token's lifetime belongs to the
                        // application clock, the same one that issued it (and the one tests control).
                        LifetimeValidator = (notBefore, expires, _, _) =>
                        {
                            var now = clock.GetUtcNow().UtcDateTime;
                            return (notBefore is null || notBefore.Value - Skew <= now)
                                && expires is { } end
                                && now < end + Skew;
                        },
                    };
                }
            );

        services.AddAuthorizationBuilder().AddRolePolicies();
        return services;
    }
}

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
