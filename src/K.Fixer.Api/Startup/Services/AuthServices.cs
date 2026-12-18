using K.Fixer.Api.Common.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace K.Fixer.Api.Startup.Services;

internal static class AuthServices
{
    private static readonly TimeSpan Skew = TimeSpan.FromSeconds(30);

    extension(WebApplicationBuilder builder)
    {
        /// <summary>JWT bearer sign-in, the demo sign-in switch and one policy per role.</summary>
        public void AddAuth()
        {
            builder
                .Services.AddOptions<JwtOptions>()
                .BindConfiguration(JwtOptions.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            builder
                .Services.AddOptions<DemoSignInOptions>()
                .BindConfiguration(DemoSignInOptions.SectionName);

            builder.Services.AddSingleton<AccessTokenIssuer>();
            builder.Services.AddSingleton<PasswordVerifier>();

            builder
                .Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer();
            builder
                .Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<JwtOptions>, TimeProvider>(Configure);

            builder.Services.AddAuthorizationBuilder().AddRolePolicies();
        }
    }

    private static void Configure(
        JwtBearerOptions bearer,
        IOptions<JwtOptions> options,
        TimeProvider clock
    )
    {
        var jwt = options.Value;

        // Claims keep their JWT names (sub, role...) - AppClaims is the only list of them.
        bearer.MapInboundClaims = false;
        bearer.TimeProvider = clock;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = AccessTokenIssuer.SigningKey(jwt),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = AppClaims.Name,
            RoleClaimType = AppClaims.Role,
            ClockSkew = Skew,
            // The default check reads DateTime.UtcNow; the token's lifetime belongs to the application clock,
            // the same one that issued it (and the one tests control).
            LifetimeValidator = (notBefore, expires, _, _) =>
            {
                var now = clock.GetUtcNow().UtcDateTime;
                return (notBefore is null || notBefore.Value - Skew <= now)
                    && expires is { } end
                    && now < end + Skew;
            },
        };
    }
}
