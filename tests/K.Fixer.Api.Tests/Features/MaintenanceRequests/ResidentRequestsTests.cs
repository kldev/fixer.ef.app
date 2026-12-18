using System.Net;
using K.Fixer.Api.Common.Paging;
using K.Fixer.Api.Features.MaintenanceRequests;
using K.Fixer.Api.Tests.Infrastructure;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Domain.Users;

namespace K.Fixer.Api.Tests.Features.MaintenanceRequests;

[Collection(ApiCollection.Name)]
public sealed class ResidentRequestsTests(ApiFactory api)
{
    private static ReportRequest.Request NewReport() =>
        new("Broken window", "The kitchen window does not close.");

    [Fact]
    public async Task ShouldFileTheRequestForTheBuildingTheResidentLivesIn()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var client = api.ClientFor(company.Resident);

        // Act
        var response = await client.PostJsonAsync(ApiEndpoints.MyRequests.Report, NewReport());

        // Assert
        var created = await response.ReadAsync<ResidentRequestResponse>(HttpStatusCode.Created);
        Assert.Equal(
            ApiEndpoints.MyRequests.ById(created.RequestId),
            response.Headers.Location?.OriginalString
        );
        Assert.Equal(MaintenanceStatus.New, created.Status);
        Assert.Equal(MaintenancePriority.Low, created.Priority);
        Assert.Equal(api.Clock.GetUtcNow(), created.CreatedAt);

        var stored = await api.LoadRequestAsync(created.RequestId);
        Assert.Equal(company.BuildingDbId, stored.BuildingId);
        Assert.Equal(company.Resident.Id, stored.ReportedById);
        Assert.Null(stored.AssignedToId);
    }

    [Fact]
    public async Task ShouldRefuseResidentWithoutABuilding()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var homeless = await api.AddUserAsync(company, UserRole.Resident);

        // Act
        var response = await api.ClientFor(homeless)
            .PostJsonAsync(ApiEndpoints.MyRequests.Report, NewReport());

        // Assert
        await response.AssertConflictAsync("resident.no-building");
    }

    [Fact]
    public async Task ShouldRejectReportWithoutTitle()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();

        // Act
        var response = await api.ClientFor(company.Resident)
            .PostJsonAsync(ApiEndpoints.MyRequests.Report, NewReport() with { Title = " " });

        // Assert
        await response.AssertValidationErrorAsync(nameof(ReportRequest.Request.Title));
    }

    [Fact]
    public async Task ShouldEditOwnNewRequest()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var requestId = await api.ReportRequestAsync(company);

        // Act
        var response = await api.ClientFor(company.Resident)
            .PutJsonAsync(
                ApiEndpoints.MyRequests.ById(requestId),
                new ReportRequest.Request("New title", "New description")
            );

        // Assert
        var edited = await response.ReadAsync<ResidentRequestResponse>();
        Assert.Equal(("New title", "New description"), (edited.Title, edited.Description));
        var stored = await api.LoadRequestAsync(requestId);
        Assert.Equal(company.Resident.Id, stored.ModifiedByUserId);
    }

    [Fact]
    public async Task ShouldRefuseEditOnceTheCompanyAssignedTheRequest()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var requestId = await api.ReportRequestAsync(company, TestData.Assigned);

        // Act
        var response = await api.ClientFor(company.Resident)
            .PutJsonAsync(ApiEndpoints.MyRequests.ById(requestId), NewReport());

        // Assert
        await response.AssertConflictAsync("maintenance-request.invalid-status");
    }

    [Fact]
    public async Task ShouldHideRequestsOfOtherResidents()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var requestId = await api.ReportRequestAsync(company);
        var neighbour = await api.AddUserAsync(company, UserRole.Resident);
        var client = api.ClientFor(neighbour);

        // Act
        var get = await client.GetAsync(
            ApiEndpoints.MyRequests.ById(requestId),
            TestContext.Current.CancellationToken
        );
        var edit = await client.PutJsonAsync(ApiEndpoints.MyRequests.ById(requestId), NewReport());
        var withdraw = await client.PostAsync(
            ApiEndpoints.MyRequests.WithdrawOf(requestId),
            null,
            TestContext.Current.CancellationToken
        );
        var list = await client.GetJsonAsync<PageResponse<ResidentRequestResponse>>(
            ApiEndpoints.MyRequests.List
        );

        // Assert
        Assert.All([get, edit, withdraw], r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Empty(list!.Items);
    }

    [Fact]
    public async Task ShouldWithdrawNewRequestAndRecordIt()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var requestId = await api.ReportRequestAsync(company);
        var client = api.ClientFor(company.Resident);

        // Act
        var response = await client.PostAsync(
            ApiEndpoints.MyRequests.WithdrawOf(requestId),
            null,
            TestContext.Current.CancellationToken
        );
        var again = await client.PostAsync(
            ApiEndpoints.MyRequests.WithdrawOf(requestId),
            null,
            TestContext.Current.CancellationToken
        );

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await again.AssertConflictAsync("maintenance-request.invalid-status");
        var stored = await api.LoadRequestAsync(requestId);
        Assert.Equal(MaintenanceStatus.Cancelled, stored.Status);
        var change = Assert.Single(stored.StatusChanges);
        Assert.Equal(
            (MaintenanceStatus.New, MaintenanceStatus.Cancelled, company.Resident.Id),
            (change.OldStatus, change.NewStatus, change.CreatedByUserId)
        );
    }

    [Fact]
    public async Task ShouldListOwnRequestsNewestFirstAndFilterByStatus()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var first = await api.ReportRequestAsync(company);
        api.Clock.Advance(TimeSpan.FromMinutes(1));
        var second = await api.ReportRequestAsync(company, TestData.Assigned);
        var client = api.ClientFor(company.Resident);

        // Act
        var all = await client.GetJsonAsync<PageResponse<ResidentRequestResponse>>(
            ApiEndpoints.MyRequests.List
        );
        var onlyNew = await client.GetJsonAsync<PageResponse<ResidentRequestResponse>>(
            $"{ApiEndpoints.MyRequests.List}?status=New"
        );

        // Assert
        Assert.Equal([second, first], all!.Items.Select(r => r.RequestId));
        Assert.Equal([first], onlyNew!.Items.Select(r => r.RequestId));
    }

    [Fact]
    public async Task ShouldKeepResidentEndpointsForResidents()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();

        // Act
        var response = await api.ClientFor(company.Technician)
            .PostJsonAsync(ApiEndpoints.MyRequests.Report, NewReport());

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
