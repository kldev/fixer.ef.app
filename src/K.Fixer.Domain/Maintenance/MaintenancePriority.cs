namespace K.Fixer.Domain.Maintenance;

/// <summary>The numeric values are the ids in the maintenance_priority_dict reference table - do not renumber.</summary>
public enum MaintenancePriority
{
    Low = 1,
    Medium,
    High,
    Urgent,
}
