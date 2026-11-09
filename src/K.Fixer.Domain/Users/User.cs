namespace K.Fixer.Domain.Users;

/// <summary>A person working for, or living in a building of, one company. Logs in with an e-mail.</summary>
public sealed class User : Entity
{
    public const int EmailMaxLength = 50;
    public const int FullNameMaxLength = 50;

    private readonly List<ResidentAssignment> _buildingAssignments = [];

    public long CompanyId { get; private set; }
    public string Email { get; private set; } = "";
    public string FullName { get; private set; } = "";
    public string PasswordHash { get; private set; } = "";
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsLocked { get; private set; }

    public IReadOnlyList<ResidentAssignment> BuildingAssignments => _buildingAssignments;

    private User() { } // EF Core

    public static User Create(
        long companyId,
        string email,
        string fullName,
        string passwordHash,
        UserRole role,
        DateTimeOffset now
    )
    {
        if (role == UserRole.Admin)
            throw new DomainException(
                "user.invalid-role",
                "Platform admins are not company users."
            );

        var user = new User
        {
            CompanyId = companyId,
            Email = email.Trim().ToLowerInvariant(),
            FullName = fullName.Trim(),
            PasswordHash = passwordHash,
            Role = role,
            IsActive = true,
        };
        user.MarkCreated(now, actorUserId: null);
        return user;
    }

    public bool CanSignIn => IsActive && !IsLocked;

    public void Lock(DateTimeOffset now)
    {
        IsLocked = true;
        MarkModified(now, actorUserId: null);
    }

    public void Deactivate(DateTimeOffset now)
    {
        IsActive = false;
        MarkModified(now, actorUserId: null);
    }

    /// <summary>The building the resident lives in at <paramref name="now"/>, if any.</summary>
    public long? CurrentBuildingId(DateTimeOffset now) =>
        _buildingAssignments.FirstOrDefault(a => a.IsActiveAt(now))?.BuildingId;

    /// <summary>
    /// Moves the resident into a building from <paramref name="from"/>; an open assignment that overlaps
    /// is ended on that day, so a resident never lives in two buildings at once.
    /// </summary>
    public void MoveInto(
        long buildingId,
        DateTimeOffset from,
        DateTimeOffset? to,
        DateTimeOffset now
    )
    {
        if (Role != UserRole.Resident)
            throw new DomainException(
                "user.not-resident",
                "Only residents can be assigned to a building."
            );

        if (to is { } end && end <= from)
            throw new DomainException(
                "user.invalid-assignment",
                "An assignment must end after it starts."
            );

        foreach (var open in _buildingAssignments.Where(a => a.ToDate is null && a.FromDate < from))
            open.End(from, now);

        _buildingAssignments.Add(ResidentAssignment.Create(buildingId, from, to, now));
    }
}
