namespace K.Fixer.Domain.Users;

/// <summary>The numeric values are the ids in the role_dict reference table - do not renumber.</summary>
public enum UserRole
{
    Admin = 1,
    CompanyAdmin = 10,
    Technician = 11,
    Resident = 12,
}
