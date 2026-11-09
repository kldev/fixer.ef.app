namespace K.Fixer.Domain.Maintenance;

/// <summary>
/// A resident's report of something to fix in their building, followed through to the end by the company.
/// The aggregate root: status, assignment and the status history change only through its methods,
/// so every status move is checked against <see cref="MaintenanceStatus"/> and recorded.
/// </summary>
public sealed class MaintenanceRequest : Entity
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;
    public const int ResolutionNoteMaxLength = 2000;

    private readonly List<MaintenanceStatusChange> _statusChanges = [];

    public long BuildingId { get; private set; }
    public long ReportedById { get; private set; }
    public long? AssignedToId { get; private set; }

    public string Title { get; private set; } = "";
    public string Description { get; private set; } = "";
    public MaintenanceStatus Status { get; private set; }
    public MaintenancePriority Priority { get; private set; }
    public string? ResolutionNote { get; private set; }

    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public IReadOnlyList<MaintenanceStatusChange> StatusChanges => _statusChanges;

    private MaintenanceRequest() { } // EF Core

    public static MaintenanceRequest Report(
        long buildingId,
        long residentId,
        string title,
        string description,
        DateTimeOffset now
    )
    {
        var request = new MaintenanceRequest
        {
            BuildingId = buildingId,
            ReportedById = residentId,
            Title = title.Trim(),
            Description = description.Trim(),
            Status = MaintenanceStatus.New,
            Priority = MaintenancePriority.Low,
        };
        request.MarkCreated(now, residentId);
        return request;
    }

    public bool IsFinished => Status is MaintenanceStatus.Closed or MaintenanceStatus.Cancelled;

    // --- Resident ---

    public void Edit(long residentId, string title, string description, DateTimeOffset now)
    {
        EnsureReporter(residentId);
        EnsureStatus("edited", MaintenanceStatus.New);

        Title = title.Trim();
        Description = description.Trim();
        MarkModified(now, residentId);
    }

    public void Withdraw(long residentId, DateTimeOffset now)
    {
        EnsureReporter(residentId);
        EnsureStatus("withdrawn", MaintenanceStatus.New);

        MoveTo(MaintenanceStatus.Cancelled, residentId, now);
    }

    // --- Company admin ---

    public void AssignTo(long technicianId, long companyAdminId, DateTimeOffset now)
    {
        EnsureStatus("assigned", MaintenanceStatus.New);

        AssignedToId = technicianId;
        MoveTo(MaintenanceStatus.Assigned, companyAdminId, now);
    }

    public void ChangePriority(
        MaintenancePriority priority,
        long companyAdminId,
        DateTimeOffset now
    )
    {
        if (IsFinished)
            throw new DomainException(
                "maintenance-request.finished",
                $"The priority of a {Status} request cannot be changed."
            );

        if (Priority == priority)
            return;

        Priority = priority;
        MarkModified(now, companyAdminId);
    }

    public void Close(long companyAdminId, DateTimeOffset now)
    {
        EnsureStatus("closed", MaintenanceStatus.Completed);
        MoveTo(MaintenanceStatus.Closed, companyAdminId, now);
    }

    public void Reopen(long companyAdminId, DateTimeOffset now)
    {
        EnsureStatus("reopened", MaintenanceStatus.Completed);

        CompletedAt = null;
        MoveTo(MaintenanceStatus.Reopened, companyAdminId, now);
    }

    public void Cancel(long companyAdminId, DateTimeOffset now)
    {
        if (IsFinished)
            throw new DomainException(
                "maintenance-request.finished",
                $"The request is already {Status}."
            );

        MoveTo(MaintenanceStatus.Cancelled, companyAdminId, now);
    }

    // --- Technician ---

    public void Start(long technicianId, DateTimeOffset now)
    {
        EnsureAssignedTo(technicianId);
        EnsureStatus("started", MaintenanceStatus.Assigned, MaintenanceStatus.Reopened);

        StartedAt = now;
        MoveTo(MaintenanceStatus.InProgress, technicianId, now);
    }

    public void Complete(long technicianId, string resolutionNote, DateTimeOffset now)
    {
        EnsureAssignedTo(technicianId);
        EnsureStatus("completed", MaintenanceStatus.InProgress);

        ResolutionNote = resolutionNote.Trim();
        CompletedAt = now;
        MoveTo(MaintenanceStatus.Completed, technicianId, now);
    }

    private void MoveTo(MaintenanceStatus newStatus, long actorUserId, DateTimeOffset now)
    {
        _statusChanges.Add(MaintenanceStatusChange.Record(Status, newStatus, actorUserId, now));
        Status = newStatus;
        MarkModified(now, actorUserId);
    }

    private void EnsureStatus(string action, params ReadOnlySpan<MaintenanceStatus> allowed)
    {
        if (!allowed.Contains(Status))
            throw new DomainException(
                "maintenance-request.invalid-status",
                $"A {Status} request cannot be {action}; it has to be {string.Join(" or ", allowed.ToArray())}."
            );
    }

    private void EnsureReporter(long residentId)
    {
        if (ReportedById != residentId)
            throw new DomainException(
                "maintenance-request.not-reporter",
                "Only the resident who reported the request can change it."
            );
    }

    private void EnsureAssignedTo(long technicianId)
    {
        if (AssignedToId != technicianId)
            throw new DomainException(
                "maintenance-request.not-assignee",
                "The request is assigned to another technician."
            );
    }
}
