using K.Fixer.Domain.Companies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace K.Fixer.Persistence.Configurations;

internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ConfigureEntity("company");

        builder
            .Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(Company.NameMaxLength)
            .IsRequired();
        builder.Property(x => x.TaxId).HasColumnName("tax_id").HasMaxLength(30).IsRequired();
        builder
            .Property(x => x.ContactEmail)
            .HasColumnName("contact_email")
            .HasMaxLength(Company.ContactEmailMaxLength);
        builder.Property(x => x.ContactPhone).HasColumnName("contact_phone").HasMaxLength(25);
        builder.Property(x => x.IsActive).HasColumnName("is_active");

        builder.HasIndex(x => x.Name).IsUnique();
        builder.HasIndex(x => x.TaxId).IsUnique();
        builder.HasIndex(x => x.ContactPhone);
    }
}
