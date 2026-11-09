namespace K.Fixer.Domain.Companies;

/// <summary>A property management company: owns buildings and employs company admins and technicians.</summary>
public sealed class Company : Entity
{
    public const int NameMaxLength = 100;
    public const int TaxIdMaxLength = 20;
    public const int ContactEmailMaxLength = 100;
    public const int ContactPhoneMaxLength = 20;

    public string Name { get; private set; } = "";
    public string TaxId { get; private set; } = "";
    public string? ContactEmail { get; private set; }
    public string? ContactPhone { get; private set; }
    public bool IsActive { get; private set; }

    private Company() { } // EF Core

    public static Company Register(CompanyDetails details, DateTimeOffset now, Guid? gid = null)
    {
        var company = new Company { IsActive = true };
        if (gid is { } fixedGid)
            company.UseGid(fixedGid);

        company.Apply(details);
        company.MarkCreated(now, actorUserId: null);
        return company;
    }

    public void ChangeDetails(CompanyDetails details, DateTimeOffset now)
    {
        Apply(details);
        MarkModified(now, actorUserId: null);
    }

    public void Deactivate(DateTimeOffset now)
    {
        IsActive = false;
        MarkModified(now, actorUserId: null);
    }

    private void Apply(CompanyDetails details)
    {
        Name = details.Name.Trim();
        TaxId = details.TaxId.Trim();
        ContactEmail = NullIfBlank(details.ContactEmail);
        ContactPhone = NullIfBlank(details.ContactPhone);
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed record CompanyDetails(
    string Name,
    string TaxId,
    string? ContactEmail,
    string? ContactPhone
);
