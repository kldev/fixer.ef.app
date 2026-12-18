using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using K.Fixer.Domain;
using K.Fixer.Domain.Companies;
using K.Fixer.Persistence;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.Companies;

/// <summary>Body of register and update: the details the platform admin keeps about a company.</summary>
public sealed record CompanyRequest(
    [property: Description("Unique among companies.")]
    [Required, MaxLength(Company.NameMaxLength)]
        string Name,
    [property: Description("Tax identification number (NIP), unique among companies.")]
    [Required, MaxLength(Company.TaxIdMaxLength)]
        string TaxId,
    [property: Description("Optional.")]
    [EmailAddress, MaxLength(Company.ContactEmailMaxLength)]
        string? ContactEmail,
    [property: Description("Optional.")]
    [Phone, MaxLength(Company.ContactPhoneMaxLength)]
        string? ContactPhone
)
{
    internal CompanyDetails ToDetails() => new(Name, TaxId, ContactEmail, ContactPhone);
}

internal static class CompanyUniqueness
{
    extension(AppDbContext db)
    {
        /// <summary>Friendly 409 before the unique index would answer with a generic one.</summary>
        public async Task EnsureUniqueAsync(
            CompanyDetails details,
            long? exceptCompanyId,
            CancellationToken ct
        )
        {
            var name = details.Name.Trim();
            var taxId = details.TaxId.Trim();
            var others = db.Companies.IgnoreQueryFilters().Where(c => c.Id != exceptCompanyId);

            if (await others.AnyAsync(c => c.Name == name, ct))
                throw new DomainException(
                    "company.name-taken",
                    $"A company named '{name}' already exists."
                );

            if (await others.AnyAsync(c => c.TaxId == taxId, ct))
                throw new DomainException(
                    "company.tax-id-taken",
                    $"A company with tax ID '{taxId}' already exists."
                );
        }
    }
}
