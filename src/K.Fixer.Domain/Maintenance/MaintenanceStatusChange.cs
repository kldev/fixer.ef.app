namespace K.Fixer.Domain.Maintenance;

/// <summary>One move of a request between statuses: the history the company sees. Written only by the request.</summary>
public sealed class MaintenanceStatusChange : Entity
{
    public long MaintenanceRequestId { get; private set; }
    public MaintenanceStatus OldStatus { get; private set; }
    public MaintenanceStatus NewStatus { get; private set; }
    public DateTimeOffset ChangedAt { get; private set; }

    private MaintenanceStatusChange() { } // EF Core

    internal static MaintenanceStatusChange Record(
        MaintenanceStatus oldStatus,
        MaintenanceStatus newStatus,
        long actorUserId,
        DateTimeOffset now
    )
    {
        var change = new MaintenanceStatusChange
        {
            OldStatus = oldStatus,
            NewStatus = newStatus,
            ChangedAt = now,
        };
        change.MarkCreated(now, actorUserId);
        return change;
    }
}
