using K.Fixer.Domain.Buildings;
using K.Fixer.Domain.Companies;
using K.Fixer.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace K.Fixer.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ConfigureEntity("users");

        builder.Property(x => x.CompanyId).HasColumnName("company_id");
        builder
            .Property(x => x.Email)
            .HasColumnName("email")
            .HasMaxLength(User.EmailMaxLength)
            .IsRequired();
        builder
            .Property(x => x.FullName)
            .HasColumnName("full_name")
            .HasMaxLength(User.FullNameMaxLength)
            .IsRequired();
        builder
            .Property(x => x.PasswordHash)
            .HasColumnName("password")
            .HasMaxLength(100)
            .IsRequired();
        builder.Property(x => x.Role).HasColumnName("role").IsRequired();
        builder.Property(x => x.IsActive).HasColumnName("is_active");
        builder.Property(x => x.IsLocked).HasColumnName("is_locked");

        builder.HasIndex(x => x.Email).IsUnique();
        builder.HasIndex(x => x.Role);

        builder
            .HasOne<Company>()
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasMany(x => x.BuildingAssignments)
            .WithOne()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(x => x.BuildingAssignments).HasField("_buildingAssignments");
    }
}

internal sealed class ResidentAssignmentConfiguration : IEntityTypeConfiguration<ResidentAssignment>
{
    public void Configure(EntityTypeBuilder<ResidentAssignment> builder)
    {
        builder.ConfigureEntity("resident_building_assignments");

        builder.Property(x => x.UserId).HasColumnName("user_id");
        builder.Property(x => x.BuildingId).HasColumnName("building_id");
        builder.Property(x => x.FromDate).HasColumnName("from_date");
        builder.Property(x => x.ToDate).HasColumnName("to_date");

        builder.HasIndex(x => x.UserId);
        builder.HasIndex(x => x.BuildingId);
        builder.HasIndex(x => new { x.UserId, x.FromDate });
        builder.HasIndex(x => new { x.UserId, x.ToDate });

        builder
            .HasOne<Building>()
            .WithMany()
            .HasForeignKey(x => x.BuildingId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class AdminUserConfiguration : IEntityTypeConfiguration<AdminUser>
{
    public void Configure(EntityTypeBuilder<AdminUser> builder)
    {
        builder.ToTable("admin_users");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Gid).HasColumnName("gid");
        builder.Property(x => x.UserName).HasColumnName("user_name").HasMaxLength(100).IsRequired();
        builder
            .Property(x => x.PasswordHash)
            .HasColumnName("password")
            .HasMaxLength(100)
            .IsRequired();
        builder.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(50).IsRequired();

        builder.HasIndex(x => x.UserName).IsUnique();
    }
}
