namespace K.Fixer.Api;

/// <summary>
/// Every route of the API. Endpoints map the templates, tests and Location headers build URLs with the
/// methods next to them - one place to change a route.
/// </summary>
internal static class ApiEndpoints
{
    public const string Base = "/api/v1";

    public static class Auth
    {
        private const string Root = $"{Base}/auth";

        public const string Login = $"{Root}/login";
        public const string Me = $"{Root}/me";
        public const string DemoAccounts = $"{Root}/demo-accounts";
        public const string DemoLogin = $"{Root}/demo-login";
    }

    /// <summary>Platform admin: every company.</summary>
    public static class Companies
    {
        private const string Root = $"{Base}/companies";

        public const string List = Root;
        public const string Register = Root;
        public const string Get = $"{Root}/{{companyId:guid}}";
        public const string Update = Get;
        public const string Technicians = $"{Get}/technicians";
        public const string Buildings = $"{Get}/buildings";
        public const string Building = $"{Buildings}/{{buildingId:guid}}";

        public static string ById(Guid companyId) => $"{Root}/{companyId}";

        public static string TechniciansOf(Guid companyId) => $"{ById(companyId)}/technicians";

        public static string BuildingsOf(Guid companyId) => $"{ById(companyId)}/buildings";

        public static string BuildingOf(Guid companyId, Guid buildingId) =>
            $"{BuildingsOf(companyId)}/{buildingId}";
    }

    /// <summary>Company admin: the company from the token.</summary>
    public static class MyCompany
    {
        private const string Root = $"{Base}/my-company";

        public const string Buildings = $"{Root}/buildings";
        public const string Building = $"{Buildings}/{{buildingId:guid}}";
        public const string Technicians = $"{Root}/technicians";

        public const string Requests = $"{Root}/maintenance-requests";
        public const string Request = $"{Requests}/{{requestId:guid}}";
        public const string Assignment = $"{Request}/assignment";
        public const string Priority = $"{Request}/priority";
        public const string Cancel = $"{Request}/cancel";
        public const string Close = $"{Request}/close";
        public const string Reopen = $"{Request}/reopen";

        public static string BuildingById(Guid buildingId) => $"{Buildings}/{buildingId}";

        public static string RequestById(Guid requestId) => $"{Requests}/{requestId}";

        public static string AssignmentOf(Guid requestId) => $"{RequestById(requestId)}/assignment";

        public static string PriorityOf(Guid requestId) => $"{RequestById(requestId)}/priority";

        public static string CancelOf(Guid requestId) => $"{RequestById(requestId)}/cancel";

        public static string CloseOf(Guid requestId) => $"{RequestById(requestId)}/close";

        public static string ReopenOf(Guid requestId) => $"{RequestById(requestId)}/reopen";
    }

    /// <summary>Resident: requests they reported.</summary>
    public static class MyRequests
    {
        private const string Root = $"{Base}/my/maintenance-requests";

        public const string List = Root;
        public const string Report = Root;
        public const string Get = $"{Root}/{{requestId:guid}}";
        public const string Edit = Get;
        public const string Withdraw = $"{Get}/withdraw";

        public static string ById(Guid requestId) => $"{Root}/{requestId}";

        public static string WithdrawOf(Guid requestId) => $"{ById(requestId)}/withdraw";
    }

    /// <summary>Technician: requests assigned to them.</summary>
    public static class MyTasks
    {
        private const string Root = $"{Base}/my/assigned-requests";

        public const string List = Root;
        public const string Start = $"{Root}/{{requestId:guid}}/start";
        public const string Complete = $"{Root}/{{requestId:guid}}/complete";

        public static string StartOf(Guid requestId) => $"{Root}/{requestId}/start";

        public static string CompleteOf(Guid requestId) => $"{Root}/{requestId}/complete";
    }
}
