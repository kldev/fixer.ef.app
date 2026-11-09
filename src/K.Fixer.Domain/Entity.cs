namespace K.Fixer.Domain;

/// <summary>
/// Identity and audit columns shared by every table: a database key (<see cref="Id"/>, never leaves the API)
/// and a public identifier (<see cref="Gid"/>, the one clients see).
/// </summary>
public abstract class Entity
{
    public long Id { get; private set; }
    public Guid Gid { get; private set; } = Guid.CreateVersion7();

    public DateTimeOffset CreatedAt { get; private set; }
    public long? CreatedByUserId { get; private set; }
    public DateTimeOffset? ModifiedAt { get; private set; }
    public long? ModifiedByUserId { get; private set; }

    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    /// <param name="now">When the row was created.</param>
    /// <param name="actorUserId">The user behind the change; null for the platform admin and for seeding.</param>
    protected void MarkCreated(DateTimeOffset now, long? actorUserId)
    {
        CreatedAt = now;
        CreatedByUserId = actorUserId;
    }

    /// <param name="now">When the row was changed.</param>
    /// <param name="actorUserId">The user behind the change; null for the platform admin.</param>
    protected void MarkModified(DateTimeOffset now, long? actorUserId)
    {
        ModifiedAt = now;
        ModifiedByUserId = actorUserId;
    }

    /// <summary>Lets reference data keep a fixed public identifier (seeding, tests).</summary>
    protected void UseGid(Guid gid) => Gid = gid;
}
