using System.Linq.Expressions;
using K.Fixer.Domain.Companies;

namespace K.Fixer.Api.Features.Companies;

public sealed record CompanyResponse(
    Guid CompanyId,
    string Name,
    string TaxId,
    string? ContactEmail,
    string? ContactPhone,
    bool IsActive,
    DateTimeOffset CreatedAt
)
{
    /// <summary>For use inside an EF query: only these columns are selected.</summary>
    internal static readonly Expression<Func<Company, CompanyResponse>> Projection =
        c => new CompanyResponse(
            c.Gid,
            c.Name,
            c.TaxId,
            c.ContactEmail,
            c.ContactPhone,
            c.IsActive,
            c.CreatedAt
        );

    private static readonly Func<Company, CompanyResponse> Map = Projection.Compile();

    /// <summary>For a company already loaded (after a write).</summary>
    internal static CompanyResponse From(Company company) => Map(company);
}
