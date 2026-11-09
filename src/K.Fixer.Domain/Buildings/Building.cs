namespace K.Fixer.Domain.Buildings;

/// <summary>A building managed by one company. Residents live in it and report maintenance requests for it.</summary>
public sealed class Building : Entity
{
    public const int NameMaxLength = 150;
    public const int AddressMaxLength = 200;

    public long CompanyId { get; private set; }
    public string Name { get; private set; } = "";
    public string Address { get; private set; } = "";
    public bool IsActive { get; private set; }

    private Building() { } // EF Core

    public static Building Register(
        long companyId,
        string name,
        string address,
        DateTimeOffset now,
        Guid? gid = null
    )
    {
        var building = new Building
        {
            CompanyId = companyId,
            Name = name.Trim(),
            Address = address.Trim(),
            IsActive = true,
        };
        if (gid is { } fixedGid)
            building.UseGid(fixedGid);

        building.MarkCreated(now, actorUserId: null);
        return building;
    }

    public void ChangeDetails(string name, string address, DateTimeOffset now, long? actorUserId)
    {
        Name = name.Trim();
        Address = address.Trim();
        MarkModified(now, actorUserId);
    }
}
