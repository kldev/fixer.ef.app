using K.Fixer.Domain.Buildings;
using K.Fixer.Domain.Companies;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Domain.Users;
using K.Fixer.Persistence.ReferenceData;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<User> Users => Set<User>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();

    internal DbSet<RoleDict> Roles => Set<RoleDict>();
    internal DbSet<MaintenanceStatusDict> MaintenanceStatuses => Set<MaintenanceStatusDict>();
    internal DbSet<MaintenancePriorityDict> MaintenancePriorities => Set<MaintenancePriorityDict>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        // Enums are stored by name: readable in SQL and safe when a value is inserted in the middle.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(50);
}
