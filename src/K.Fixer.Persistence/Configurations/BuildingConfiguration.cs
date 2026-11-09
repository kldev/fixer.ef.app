using K.Fixer.Domain.Buildings;
using K.Fixer.Domain.Companies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace K.Fixer.Persistence.Configurations;

internal sealed class BuildingConfiguration : IEntityTypeConfiguration<Building>
{
    public void Configure(EntityTypeBuilder<Building> builder)
    {
        builder.ConfigureEntity("building");

        builder.Property(x => x.CompanyId).HasColumnName("company_id");
        builder
            .Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(Building.NameMaxLength)
            .IsRequired();
        builder
            .Property(x => x.Address)
            .HasColumnName("address")
            .HasMaxLength(Building.AddressMaxLength)
            .IsRequired();
        builder.Property(x => x.IsActive).HasColumnName("is_active");

        builder.HasIndex(x => x.CompanyId);
        builder.HasIndex(x => new { x.CompanyId, x.Name }).IsUnique();

        builder
            .HasOne<Company>()
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
