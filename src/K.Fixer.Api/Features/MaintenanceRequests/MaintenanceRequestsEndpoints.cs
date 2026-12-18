using K.Fixer.Api.Common.Auth;
using K.Fixer.Api.Common.Endpoints;

namespace K.Fixer.Api.Features.MaintenanceRequests;

internal sealed class MaintenanceRequestsEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var resident = app.MapGroup("")
            .WithTags(ApiTags.ResidentRequests)
            .RequireAuthorization(Policies.Resident);
        GetMyRequests.Map(resident);
        GetMyRequest.Map(resident);
        ReportRequest.Map(resident);
        EditMyRequest.Map(resident);
        WithdrawMyRequest.Map(resident);

        var company = app.MapGroup("")
            .WithTags(ApiTags.CompanyRequests)
            .RequireAuthorization(Policies.CompanyAdmin);
        GetCompanyRequests.Map(company);
        GetCompanyRequest.Map(company);
        AssignTechnician.Map(company);
        ChangePriority.Map(company);
        CancelRequest.Map(company);
        CloseRequest.Map(company);
        ReopenRequest.Map(company);

        var technician = app.MapGroup("")
            .WithTags(ApiTags.TechnicianRequests)
            .RequireAuthorization(Policies.Technician);
        GetAssignedRequests.Map(technician);
        StartWork.Map(technician);
        CompleteWork.Map(technician);
    }
}
