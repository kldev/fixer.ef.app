using K.Fixer.Domain.Buildings;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace K.Fixer.Persistence.Configurations;

internal sealed class MaintenanceRequestConfiguration : IEntityTypeConfiguration<MaintenanceRequest>
{
    public void Configure(EntityTypeBuilder<MaintenanceRequest> builder)
    {
        builder.ConfigureEntity("maintenance_requests");

        builder.Property(x => x.BuildingId).HasColumnName("building_id");
        builder.Property(x => x.ReportedById).HasColumnName("reported_by_id");
        builder.Property(x => x.AssignedToId).HasColumnName("assigned_to_id");

        builder
            .Property(x => x.Title)
            .HasColumnName("title")
            .HasMaxLength(MaintenanceRequest.TitleMaxLength)
            .IsRequired();
        builder
            .Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(MaintenanceRequest.DescriptionMaxLength)
            .IsRequired();
        builder
            .Property(x => x.ResolutionNote)
            .HasColumnName("resolution_note")
            .HasMaxLength(MaintenanceRequest.ResolutionNoteMaxLength);
        builder.Property(x => x.Status).HasColumnName("status");
        builder.Property(x => x.Priority).HasColumnName("priority");
        builder.Property(x => x.StartedAt).HasColumnName("start_date_at_utc");
        builder.Property(x => x.CompletedAt).HasColumnName("end_date_at_utc");

        // PostgreSQL's xmin system column as a concurrency token: two people moving the same request at once
        // get one success and one 409 instead of a silently lost status change.
        builder.Property<uint>("Version").IsRowVersion();

        builder.HasIndex(x => x.BuildingId);
        builder.HasIndex(x => x.ReportedById);
        builder.HasIndex(x => x.AssignedToId);
        builder.HasIndex(x => x.Status);

        builder
            .HasOne<Building>()
            .WithMany()
            .HasForeignKey(x => x.BuildingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.ReportedById)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.AssignedToId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasMany(x => x.StatusChanges)
            .WithOne()
            .HasForeignKey(x => x.MaintenanceRequestId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.StatusChanges).HasField("_statusChanges");
    }
}

internal sealed class MaintenanceStatusChangeConfiguration
    : IEntityTypeConfiguration<MaintenanceStatusChange>
{
    public void Configure(EntityTypeBuilder<MaintenanceStatusChange> builder)
    {
        builder.ConfigureEntity("maintenance_requests_change_status_log");

        builder.Property(x => x.MaintenanceRequestId).HasColumnName("maintenance_request_id");
        builder.Property(x => x.OldStatus).HasColumnName("old_status");
        builder.Property(x => x.NewStatus).HasColumnName("new_status");
        builder.Property(x => x.ChangedAt).HasColumnName("change_date_at_utc");

        builder.HasIndex(x => x.MaintenanceRequestId);
    }
}
