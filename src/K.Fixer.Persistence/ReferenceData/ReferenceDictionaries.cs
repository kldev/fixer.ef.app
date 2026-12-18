using K.Fixer.Domain.Maintenance;
using K.Fixer.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace K.Fixer.Persistence.ReferenceData;

// Lookup tables for reports and people reading the database directly. The application works with the enums;
// these rows mirror them (id = enum value) and are kept in sync by ReferenceDataSeeder (K.Fixer.Seed).

internal abstract class DictionaryRow
{
    public int Id { get; init; }
    public string NameEn { get; init; } = "";
    public string NamePl { get; init; } = "";
}

internal sealed class RoleDict : DictionaryRow
{
    public string Role { get; init; } = "";
}

internal sealed class MaintenanceStatusDict : DictionaryRow
{
    public string Status { get; init; } = "";
}

internal sealed class MaintenancePriorityDict : DictionaryRow
{
    public string Priority { get; init; } = "";
}

internal sealed class RoleDictConfiguration : IEntityTypeConfiguration<RoleDict>
{
    public void Configure(EntityTypeBuilder<RoleDict> builder)
    {
        builder.ToTable("role_dict");
        builder.ConfigureDictionary();
        builder.Property(x => x.Role).HasColumnName("role").HasMaxLength(100).IsRequired();
        builder.HasIndex(x => x.Role).IsUnique();
    }
}

internal sealed class MaintenanceStatusDictConfiguration
    : IEntityTypeConfiguration<MaintenanceStatusDict>
{
    public void Configure(EntityTypeBuilder<MaintenanceStatusDict> builder)
    {
        builder.ToTable("maintenance_status_dict");
        builder.ConfigureDictionary();
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(100).IsRequired();
        builder.HasIndex(x => x.Status).IsUnique();
    }
}

internal sealed class MaintenancePriorityDictConfiguration
    : IEntityTypeConfiguration<MaintenancePriorityDict>
{
    public void Configure(EntityTypeBuilder<MaintenancePriorityDict> builder)
    {
        builder.ToTable("maintenance_priority_dict");
        builder.ConfigureDictionary();
        builder.Property(x => x.Priority).HasColumnName("priority").HasMaxLength(100).IsRequired();
        builder.HasIndex(x => x.Priority).IsUnique();
    }
}

internal static class DictionaryConfiguration
{
    extension<T>(EntityTypeBuilder<T> builder)
        where T : DictionaryRow
    {
        public void ConfigureDictionary()
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            builder.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(100).IsRequired();
            builder.Property(x => x.NamePl).HasColumnName("name_pl").HasMaxLength(100);
        }
    }
}

/// <summary>Display names of the enum values, in the order of the enums.</summary>
internal static class ReferenceNames
{
    public static (string En, string Pl) Of(UserRole role) =>
        role switch
        {
            UserRole.Admin => ("Platform admin", "Administrator platformy"),
            UserRole.CompanyAdmin => ("Company admin", "Administrator firmy"),
            UserRole.Technician => ("Technician", "Technik"),
            UserRole.Resident => ("Resident", "Mieszkaniec"),
            _ => (role.ToString(), role.ToString()),
        };

    public static (string En, string Pl) Of(MaintenanceStatus status) =>
        status switch
        {
            MaintenanceStatus.New => ("New", "Nowe"),
            MaintenanceStatus.Assigned => ("Assigned", "Przypisane"),
            MaintenanceStatus.InProgress => ("In progress", "W realizacji"),
            MaintenanceStatus.Completed => ("Completed", "Wykonane"),
            MaintenanceStatus.Closed => ("Closed", "Zamknięte"),
            MaintenanceStatus.Reopened => ("Reopened", "Ponownie otwarte"),
            MaintenanceStatus.Cancelled => ("Cancelled", "Anulowane"),
            _ => (status.ToString(), status.ToString()),
        };

    public static (string En, string Pl) Of(MaintenancePriority priority) =>
        priority switch
        {
            MaintenancePriority.Low => ("Low", "Niski"),
            MaintenancePriority.Medium => ("Medium", "Średni"),
            MaintenancePriority.High => ("High", "Wysoki"),
            MaintenancePriority.Urgent => ("Urgent", "Pilny"),
            _ => (priority.ToString(), priority.ToString()),
        };
}
