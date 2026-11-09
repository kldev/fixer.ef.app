namespace K.Fixer.Api;

internal static class ApiTags
{
    public const string Auth = "Auth";
    public const string PlatformCompanies = "Platform - Companies";
    public const string PlatformBuildings = "Platform - Company buildings";
    public const string CompanyBuildings = "Company - Buildings";
    public const string CompanyTechnicians = "Company - Technicians";
    public const string CompanyRequests = "Company - Maintenance requests";
    public const string ResidentRequests = "Resident - Maintenance requests";
    public const string TechnicianRequests = "Technician - Assigned requests";

    /// <summary>In the order Scalar lists them: who signs in, then the platform, the company and the people on site.</summary>
    public static readonly IReadOnlyList<(string Name, string Description)> All =
    [
        (
            Auth,
            "Sign in and read the signed-in account. Company users sign in with an e-mail, the platform admin with a user name."
        ),
        (
            PlatformCompanies,
            "Property management companies registered on the platform. Requires the platform Admin role."
        ),
        (
            PlatformBuildings,
            "Buildings of any company, managed by the platform. Requires the platform Admin role."
        ),
        (CompanyBuildings, "Buildings of the signed-in company admin's company."),
        (
            CompanyTechnicians,
            "Technicians of the signed-in company admin's company - the people requests can be assigned to."
        ),
        (
            CompanyRequests,
            "Maintenance requests from the company's buildings: assignment, priority, review of finished work and cancellation."
        ),
        (
            ResidentRequests,
            "Requests the signed-in resident reported for the building they live in. Editable and withdrawable while still New."
        ),
        (
            TechnicianRequests,
            "Requests assigned to the signed-in technician: start the work and report it done."
        ),
    ];
}
