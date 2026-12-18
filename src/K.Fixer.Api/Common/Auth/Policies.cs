using K.Fixer.Domain.Users;
using Microsoft.AspNetCore.Authorization;

namespace K.Fixer.Api.Common.Auth;

/// <summary>One policy per role; what a role may touch inside its scope (own company, own requests) is checked by the slice.</summary>
internal static class Policies
{
    public const string Admin = nameof(UserRole.Admin);
    public const string CompanyAdmin = nameof(UserRole.CompanyAdmin);
    public const string Technician = nameof(UserRole.Technician);
    public const string Resident = nameof(UserRole.Resident);

    extension(AuthorizationBuilder builder)
    {
        public void AddRolePolicies() =>
            builder
                // Every endpoint needs a signed-in user unless it says AllowAnonymous.
                .SetFallbackPolicy(
                    new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()
                )
                .AddPolicy(Admin, p => p.RequireRole(Admin))
                .AddPolicy(CompanyAdmin, p => p.RequireRole(CompanyAdmin))
                .AddPolicy(Technician, p => p.RequireRole(Technician))
                .AddPolicy(Resident, p => p.RequireRole(Resident));
    }
}
