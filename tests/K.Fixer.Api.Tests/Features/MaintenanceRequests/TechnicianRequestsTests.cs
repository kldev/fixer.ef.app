using System.Net;
using K.Fixer.Api.Common.Paging;
using K.Fixer.Api.Features.MaintenanceRequests;
using K.Fixer.Api.Tests.Infrastructure;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Domain.Users;

namespace K.Fixer.Api.Tests.Features.MaintenanceRequests;

[Collection(ApiCollection.Name)]
public sealed class TechnicianRequestsTests(ApiFactory api)
{
    [Fact]
    public async Task ShouldCarryARequestFromReportToClosedThroughTheApi()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var resident = api.ClientFor(company.Resident);
        var admin = api.ClientFor(company.Admin);
        var technician = api.ClientFor(company.Technician);

        // Act
        var reported = await (
            await resident.PostJsonAsync(
                ApiEndpoints.MyRequests.Report,
                new ReportRequest.Request("No hot water", "Since this morning.")
            )
        ).ReadAsync<ResidentRequestResponse>(HttpStatusCode.Created);
        var id = reported.RequestId;

        await admin.PutJsonAsync(
            ApiEndpoints.MyCompany.AssignmentOf(id),
            new AssignTechnician.Request(company.Technician.UserId)
        );
        await technician.PostAsync(
            ApiEndpoints.MyTasks.StartOf(id),
            null,
            TestContext.Current.CancellationToken
        );
        await technician.PostJsonAsync(
            ApiEndpoints.MyTasks.CompleteOf(id),
            new CompleteWork.Request("Not enough.")
        );
        await admin.PostAsync(
            ApiEndpoints.MyCompany.ReopenOf(id),
            null,
            TestContext.Current.CancellationToken
        );
        await technician.PostAsync(
            ApiEndpoints.MyTasks.StartOf(id),
            null,
            TestContext.Current.CancellationToken
        );
        await technician.PostJsonAsync(
            ApiEndpoints.MyTasks.CompleteOf(id),
            new CompleteWork.Request("Boiler replaced.")
        );
        var closed = await admin.PostAsync(
            ApiEndpoints.MyCompany.CloseOf(id),
            null,
            TestContext.Current.CancellationToken
        );

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, closed.StatusCode);
        var detail = await admin.GetJsonAsync<GetCompanyRequest.Response>(
            ApiEndpoints.MyCompany.RequestById(id)
        );
        Assert.Equal(MaintenanceStatus.Closed, detail!.Status);
        Assert.Equal("Boiler replaced.", detail.ResolutionNote);
        Assert.Equal(
            [
                MaintenanceStatus.Assigned,
                MaintenanceStatus.InProgress,
                MaintenanceStatus.Completed,
                MaintenanceStatus.Reopened,
                MaintenanceStatus.InProgress,
                MaintenanceStatus.Completed,
                MaintenanceStatus.Closed,
            ],
            detail.History.Select(h => h.NewStatus)
        );

        var mine = await resident.GetJsonAsync<ResidentRequestResponse>(
            ApiEndpoints.MyRequests.ById(id)
        );
        Assert.Equal(
            (MaintenanceStatus.Closed, "Boiler replaced."),
            (mine!.Status, mine.ResolutionNote)
        );
    }

    [Fact]
    public async Task ShouldListOnlyRequestsAssignedToMe()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var colleague = await api.AddUserAsync(company, UserRole.Technician);
        var mine = await api.ReportRequestAsync(company, TestData.Assigned);
        await api.ReportRequestAsync(company, (r, c, now) =>
            r.AssignTo(colleague.Id, c.Admin.Id, now)
        );
        await api.ReportRequestAsync(company);

        // Act
        var page = await api.ClientFor(company.Technician)
            .GetJsonAsync<PageResponse<GetAssignedRequests.Response>>(ApiEndpoints.MyTasks.List);

        // Assert
        var item = Assert.Single(page!.Items);
        Assert.Equal(mine, item.RequestId);
        Assert.Equal("1 Test Street, Warsaw", item.BuildingAddress);
    }

    [Fact]
    public async Task ShouldNotLetAColleagueWorkOnMyRequest()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var colleague = await api.AddUserAsync(company, UserRole.Technician);
        var requestId = await api.ReportRequestAsync(company, TestData.Assigned);

        // Act
        var response = await api.ClientFor(colleague)
            .PostAsync(
                ApiEndpoints.MyTasks.StartOf(requestId),
                null,
                TestContext.Current.CancellationToken
            );

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ShouldStartOnlyAssignedOrReopenedRequest()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var requestId = await api.ReportRequestAsync(company, TestData.InProgress);

        // Act
        var response = await api.ClientFor(company.Technician)
            .PostAsync(
                ApiEndpoints.MyTasks.StartOf(requestId),
                null,
                TestContext.Current.CancellationToken
            );

        // Assert
        await response.AssertConflictAsync("maintenance-request.invalid-status");
    }

    [Fact]
    public async Task ShouldRequireAResolutionNote()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var requestId = await api.ReportRequestAsync(company, TestData.InProgress);

        // Act
        var response = await api.ClientFor(company.Technician)
            .PostJsonAsync(
                ApiEndpoints.MyTasks.CompleteOf(requestId),
                new CompleteWork.Request("")
            );

        // Assert
        await response.AssertValidationErrorAsync(nameof(CompleteWork.Request.ResolutionNote));
    }

    [Fact]
    public async Task ShouldRecordStartAndCompletionTimes()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var requestId = await api.ReportRequestAsync(company, TestData.Assigned);
        var client = api.ClientFor(company.Technician);

        // Act
        await client.PostAsync(
            ApiEndpoints.MyTasks.StartOf(requestId),
            null,
            TestContext.Current.CancellationToken
        );
        var started = api.Clock.GetUtcNow();
        api.Clock.Advance(TimeSpan.FromHours(2));
        await client.PostJsonAsync(
            ApiEndpoints.MyTasks.CompleteOf(requestId),
            new CompleteWork.Request("Done")
        );

        // Assert
        var stored = await api.LoadRequestAsync(requestId);
        Assert.Equal((started, api.Clock.GetUtcNow()), (stored.StartedAt, stored.CompletedAt));
    }
}
