using System.Reflection;
using System.Security.Claims;
using K.Fixer.Domain.Users;

namespace K.Fixer.Api.Common.Auth;

/// <summary>
/// The signed-in user as the token describes them: what <see cref="AccessTokenIssuer"/> writes into a token and what
/// endpoints take as a parameter. The claims are read here only.
/// </summary>
public sealed record CurrentUser(
    Guid UserId,
    UserRole Role,
    string FullName,
    string? Email,
    Guid? CompanyId
) : IBindableFromHttpContext<CurrentUser>
{
    public static ValueTask<CurrentUser?> BindAsync(HttpContext context, ParameterInfo parameter) =>
        ValueTask.FromResult<CurrentUser?>(From(context.User));

    private static CurrentUser From(ClaimsPrincipal principal)
    {
        if (
            !Guid.TryParse(principal.FindFirstValue(AppClaims.Subject), out var userId)
            || !Enum.TryParse<UserRole>(principal.FindFirstValue(AppClaims.Role), out var role)
        )
            throw new UnauthenticatedException();

        return new CurrentUser(
            userId,
            role,
            principal.FindFirstValue(AppClaims.Name) ?? "",
            principal.FindFirstValue(AppClaims.Email),
            Guid.TryParse(principal.FindFirstValue(AppClaims.CompanyId), out var companyId)
                ? companyId
                : null
        );
    }
}

/// <summary>The request carries no usable identity (missing claim, account gone or disabled) - answered with 401.</summary>
internal sealed class UnauthenticatedException()
    : Exception("The request is not signed in by an active account.");
