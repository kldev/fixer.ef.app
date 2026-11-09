namespace K.Fixer.Domain.Maintenance;

/// <summary>
/// Life cycle of a <see cref="MaintenanceRequest"/>; every move goes through a method of the request.
/// <code>
///   New ──assign──► Assigned ──start──► InProgress ──complete──► Completed ──close──► Closed
///                       ▲                                            │
///                       └──────────start──── Reopened ◄──reopen──────┘
///   New / Assigned / InProgress / Completed / Reopened ──cancel──► Cancelled
/// </code>
/// The numeric values are the ids in the maintenance_status_dict reference table - do not renumber.
/// </summary>
public enum MaintenanceStatus
{
    New = 1,
    Assigned,
    InProgress,
    Completed = 20,
    Closed,
    Reopened,
    Cancelled,
}
