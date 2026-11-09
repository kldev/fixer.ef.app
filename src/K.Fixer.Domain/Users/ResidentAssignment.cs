namespace K.Fixer.Domain.Users;

/// <summary>A resident living in a building over a period. An open end (<see cref="ToDate"/> null) means "still lives there".</summary>
public sealed class ResidentAssignment : Entity
{
    public long UserId { get; private set; }
    public long BuildingId { get; private set; }
    public DateTimeOffset FromDate { get; private set; }
    public DateTimeOffset? ToDate { get; private set; }

    private ResidentAssignment() { } // EF Core

    internal static ResidentAssignment Create(
        long buildingId,
        DateTimeOffset from,
        DateTimeOffset? to,
        DateTimeOffset now
    )
    {
        var assignment = new ResidentAssignment
        {
            BuildingId = buildingId,
            FromDate = from,
            ToDate = to,
        };
        assignment.MarkCreated(now, actorUserId: null);
        return assignment;
    }

    public bool IsActiveAt(DateTimeOffset moment) =>
        FromDate <= moment && (ToDate is null || ToDate > moment);

    internal void End(DateTimeOffset at, DateTimeOffset now)
    {
        ToDate = at;
        MarkModified(now, actorUserId: null);
    }
}
