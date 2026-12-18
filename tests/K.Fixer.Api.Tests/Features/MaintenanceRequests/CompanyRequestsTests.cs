using System.Net;
using K.Fixer.Api.Common.Paging;
using K.Fixer.Api.Features.MaintenanceRequests;
using K.Fixer.Api.Tests.Infrastructure;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Domain.Users;

namespace K.Fixer.Api.Tests.Features.MaintenanceRequests;

[Collection(ApiCollection.Name)]
public sealed class CompanyRequestsTests(ApiFactory api)
{
    [Fact]
    public async Task ShouldListOnlyRequestsFromOwnBuildings()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var other = await api.CreateCompanyAsync();
        var own = await api.ReportRequestAsync(company, TestData.Assigned);
        await api.ReportRequestAsync(other);

        // Act
        var page = await api.ClientFor(company.Admin)
            .GetJsonAsync<PageResponse<GetCompanyRequests.Response>>(
                ApiEndpoints.MyCompany.Requests
            );

        // Assert
        var item = Assert.Single(page!.Items);
        Assert.Equal(own, item.RequestId);
        Assert.Equal(company.Resident.FullName, item.ReportedBy);
        Assert.Equal(company.Technician.FullName, item.AssignedTo);
    }

    [Fact]
    public async Task ShouldFilterByStatusPriorityAndTitle()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var urgent = await api.ReportRequestAsync(company, (r, c, now) =>
            r.ChangePriority(MaintenancePriority.Urgent, c.Admin.Id, now)
        );
        await api.ReportRequestAsync(company, TestData.Assigned);
        var title = (await api.LoadRequestAsync(urgent)).Title;
        var client = api.ClientFor(company.Admin);

        // Act
        var byPriority = await client.GetJsonAsync<PageResponse<GetCompanyRequests.Response>>(
            $"{ApiEndpoints.MyCompany.Requests}?priority=Urgent"
        );
        var byStatus = await client.GetJsonAsync<PageResponse<GetCompanyRequests.Response>>(
            $"{ApiEndpoints.MyCompany.Requests}?status=Assigned"
        );
        var byTitle = await client.GetJsonAsync<PageResponse<GetCompanyRequests.Response>>(
            $"{ApiEndpoints.MyCompany.Requests}?search={Uri.EscapeDataString(title[^10..].ToUpperInvariant())}"
        );

        // Assert
        Assert.Equal([urgent], byPriority!.Items.Select(r => r.RequestId));
        Assert.Equal([MaintenanceStatus.Assigned], byStatus!.Items.Select(r => r.Status));
        Assert.Equal([urgent], byTitle!.Items.Select(r => r.RequestId));
    }

    [Fact]
    public async Task ShouldAssignTechnicianAndShowItInTheHistory()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var requestId = await api.ReportRequestAsync(company);
        var client = api.ClientFor(company.Admin);

        // Act
        var response = await client.PutJsonAsync(
            ApiEndpoints.MyCompany.AssignmentOf(requestId),
            new AssignTechnician.Request(company.Technician.UserId)
        );

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var detail = await client.GetJsonAsync<GetCompanyRequest.Response>(
            ApiEndpoints.MyCompany.RequestById(requestId)
        );
        Assert.Equal(MaintenanceStatus.Assigned, detail!.Status);
        Assert.Equal(
            new GetCompanyRequest.Person(company.Technician.UserId, company.Technician.FullName),
            detail.AssignedTo
        );
        Assert.Equal(
            [
                new GetCompanyRequest.StatusChange(
                    MaintenanceStatus.New,
                    MaintenanceStatus.Assigned,
                    api.Clock.GetUtcNow(),
                    company.Admin.FullName
                ),
            ],
            detail.History
        );
    }

    [Fact]
    public async Task ShouldRefuseTechnicianWhoCannotTakeTheRequest()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var other = await api.CreateCompanyAsync();
        var locked = await api.AddUserAsync(company, UserRole.Technician, u =>
            u.Lock(api.Clock.GetUtcNow())
        );
        var requestId = await api.ReportRequestAsync(company);
        var client = api.ClientFor(company.Admin);

        // Act / Assert
        foreach (
            var candidate in new[]
            {
                other.Technician.UserId,
                company.Resident.UserId,
                locked.UserId,
                Guid.NewGuid(),
            }
        )
        {
            var response = await client.PutJsonAsync(
                ApiEndpoints.MyCompany.AssignmentOf(requestId),
                new AssignTechnician.Request(candidate)
            );
            await response.AssertValidationErrorAsync(
                nameof(AssignTechnician.Request.TechnicianId)
            );
        }

        Assert.Equal(MaintenanceStatus.New, (await api.LoadRequestAsync(requestId)).Status);
    }

    [Fact]
    public async Task ShouldRefuseAssigningRequestThatIsNotNew()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var requestId = await api.ReportRequestAsync(company, TestData.InProgress);

        // Act
        var response = await api.ClientFor(company.Admin)
            .PutJsonAsync(
                ApiEndpoints.MyCompany.AssignmentOf(requestId),
                new AssignTechnician.Request(company.Technician.UserId)
            );

        // Assert
        await response.AssertConflictAsync("maintenance-request.invalid-status");
    }

    [Fact]
    public async Task ShouldTreatRequestOfAnotherCompanyAsMissing()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var other = await api.CreateCompanyAsync();
        var foreign = await api.ReportRequestAsync(other);
        var client = api.ClientFor(company.Admin);

        // Act
        var responses = new[]
        {
            await client.GetAsync(
                ApiEndpoints.MyCompany.RequestById(foreign),
                TestContext.Current.CancellationToken
            ),
            await client.PutJsonAsync(
                ApiEndpoints.MyCompany.PriorityOf(foreign),
                new ChangePriority.Request(MaintenancePriority.High)
            ),
            await client.PostAsync(
                ApiEndpoints.MyCompany.CancelOf(foreign),
                null,
                TestContext.Current.CancellationToken
            ),
        };

        // Assert
        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }

    [Fact]
    public async Task ShouldChangePriorityUntilTheRequestIsFinished()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var open = await api.ReportRequestAsync(company, TestData.InProgress);
        var cancelled = await api.ReportRequestAsync(company, (r, c, now) =>
            r.Cancel(c.Admin.Id, now)
        );
        var client = api.ClientFor(company.Admin);

        // Act
        var changed = await client.PutJsonAsync(
            ApiEndpoints.MyCompany.PriorityOf(open),
            new ChangePriority.Request(MaintenancePriority.High)
        );
        var refused = await client.PutJsonAsync(
            ApiEndpoints.MyCompany.PriorityOf(cancelled),
            new ChangePriority.Request(MaintenancePriority.High)
        );

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        Assert.Equal(MaintenancePriority.High, (await api.LoadRequestAsync(open)).Priority);
        await refused.AssertConflictAsync("maintenance-request.finished");
    }

    [Fact]
    public async Task ShouldRejectUnknownPriority()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var requestId = await api.ReportRequestAsync(company);

        // Act
        var response = await api.ClientFor(company.Admin)
            .PutAsync(
                ApiEndpoints.MyCompany.PriorityOf(requestId),
                new StringContent(
                    """{ "priority": "Whenever" }""",
                    System.Text.Encoding.UTF8,
                    "application/json"
                ),
                TestContext.Current.CancellationToken
            );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ShouldCloseOrReopenOnlyCompletedWork()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var toClose = await api.ReportRequestAsync(company, TestData.Completed);
        var toReopen = await api.ReportRequestAsync(company, TestData.Completed);
        var notDone = await api.ReportRequestAsync(company, TestData.InProgress);
        var client = api.ClientFor(company.Admin);

        // Act
        var closed = await client.PostAsync(
            ApiEndpoints.MyCompany.CloseOf(toClose),
            null,
            TestContext.Current.CancellationToken
        );
        var reopened = await client.PostAsync(
            ApiEndpoints.MyCompany.ReopenOf(toReopen),
            null,
            TestContext.Current.CancellationToken
        );
        var refused = await client.PostAsync(
            ApiEndpoints.MyCompany.CloseOf(notDone),
            null,
            TestContext.Current.CancellationToken
        );
        var cancelClosed = await client.PostAsync(
            ApiEndpoints.MyCompany.CancelOf(toClose),
            null,
            TestContext.Current.CancellationToken
        );

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, closed.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, reopened.StatusCode);
        await refused.AssertConflictAsync("maintenance-request.invalid-status");
        await cancelClosed.AssertConflictAsync("maintenance-request.finished");
        Assert.Equal(MaintenanceStatus.Closed, (await api.LoadRequestAsync(toClose)).Status);
        var reopenedRequest = await api.LoadRequestAsync(toReopen);
        Assert.Equal(MaintenanceStatus.Reopened, reopenedRequest.Status);
        Assert.Null(reopenedRequest.CompletedAt);
    }

    [Fact]
    public async Task ShouldKeepCompanyRequestsFromTechnicians()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();

        // Act
        var response = await api.ClientFor(company.Technician)
            .GetAsync(ApiEndpoints.MyCompany.Requests, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
