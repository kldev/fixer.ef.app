using System.Net;
using K.Fixer.Api.Common.Paging;
using K.Fixer.Api.Features.MaintenanceRequests;
using K.Fixer.Api.Tests.Infrastructure;
using K.Fixer.Domain.Maintenance;
using K.Fixer.Domain.Users;
using Microsoft.AspNetCore.Hosting;

namespace K.Fixer.Api.Tests.Features.MaintenanceRequests;

[Collection(ApiCollection.Name)]
public sealed class RequestFiltersTests(ApiFactory api)
{
    /// <summary>A request reported <paramref name="daysAgo"/> days before the frozen clock.</summary>
    private Task<Guid> ReportAsync(
        TestCompany company,
        string title,
        int daysAgo,
        Action<MaintenanceRequest, DateTimeOffset>? moveAlong = null,
        long? residentId = null
    )
    {
        var at = api.Clock.GetUtcNow().AddDays(-daysAgo);
        return api.InDbAsync(async db =>
        {
            var request = MaintenanceRequest.Report(
                company.BuildingDbId,
                residentId ?? company.Resident.Id,
                title,
                "Something to fix",
                at
            );
            moveAlong?.Invoke(request, at);
            db.MaintenanceRequests.Add(request);
            await db.SaveChangesAsync();
            return request.Gid;
        });
    }

    private static async Task<List<Guid>> IdsAsync<T>(
        HttpClient client,
        string url,
        Func<T, Guid> id
    ) => (await client.GetJsonAsync<PageResponse<T>>(url))!.Items.Select(id).ToList();

    [Fact]
    public async Task ShouldSearchCompanyRequestsByPeopleAndBuildingAndFilterByTechnicianAndAssignment()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var other = await api.AddUserAsync(company, UserRole.Technician);
        var mine = await ReportAsync(company, "Leaking tap", 1, (r, at) =>
            r.AssignTo(company.Technician.Id, company.Admin.Id, at)
        );
        var theirs = await ReportAsync(company, "Broken lift", 2, (r, at) =>
            r.AssignTo(other.Id, company.Admin.Id, at)
        );
        var open = await ReportAsync(company, "Cold radiator", 3);
        var client = api.ClientFor(company.Admin);
        const string url = ApiEndpoints.MyCompany.Requests;
        Guid Id(GetCompanyRequests.Response r) => r.RequestId;

        // Act + Assert
        Assert.Equal(
            [mine],
            await IdsAsync<GetCompanyRequests.Response>(
                client,
                $"{url}?search={company.Technician.FullName}",
                Id
            )
        );
        Assert.Equal(
            [mine, theirs, open],
            await IdsAsync<GetCompanyRequests.Response>(
                client,
                $"{url}?search={company.Resident.FullName.ToUpperInvariant()}",
                Id
            )
        );
        Assert.Equal(
            [theirs],
            await IdsAsync<GetCompanyRequests.Response>(
                client,
                $"{url}?technicianId={other.UserId}",
                Id
            )
        );
        Assert.Equal(
            [open],
            await IdsAsync<GetCompanyRequests.Response>(client, $"{url}?unassigned=true", Id)
        );
        Assert.Equal(
            [mine, theirs],
            await IdsAsync<GetCompanyRequests.Response>(client, $"{url}?unassigned=false", Id)
        );
        Assert.Equal(
            [mine, theirs, open],
            await IdsAsync<GetCompanyRequests.Response>(
                client,
                $"{url}?buildingId={company.BuildingId}",
                Id
            )
        );
        Assert.Empty(
            await IdsAsync<GetCompanyRequests.Response>(
                client,
                $"{url}?buildingId={Guid.NewGuid()}",
                Id
            )
        );
    }

    [Fact]
    public async Task ShouldFilterByReportDayAndSort()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var today = DateOnly.FromDateTime(api.Clock.GetUtcNow().UtcDateTime);
        var recent = await ReportAsync(company, "Recent", 1);
        var urgent = await ReportAsync(company, "Urgent", 5, (r, at) =>
            r.ChangePriority(MaintenancePriority.Urgent, company.Admin.Id, at)
        );
        var old = await ReportAsync(company, "Old", 10);
        var client = api.ClientFor(company.Admin);
        const string url = ApiEndpoints.MyCompany.Requests;
        Guid Id(GetCompanyRequests.Response r) => r.RequestId;

        // Act + Assert
        Assert.Equal(
            [recent, urgent, old],
            await IdsAsync<GetCompanyRequests.Response>(client, url, Id)
        );
        Assert.Equal(
            [old, urgent, recent],
            await IdsAsync<GetCompanyRequests.Response>(client, $"{url}?sort=Oldest", Id)
        );
        Assert.Equal(
            [urgent, recent, old],
            await IdsAsync<GetCompanyRequests.Response>(client, $"{url}?sort=Priority", Id)
        );
        Assert.Equal(
            [urgent],
            await IdsAsync<GetCompanyRequests.Response>(
                client,
                $"{url}?from={today.AddDays(-5):yyyy-MM-dd}&to={today.AddDays(-5):yyyy-MM-dd}",
                Id
            )
        );
        Assert.Equal(
            [recent, urgent],
            await IdsAsync<GetCompanyRequests.Response>(
                client,
                $"{url}?from={today.AddDays(-6):yyyy-MM-dd}",
                Id
            )
        );
    }

    [Fact]
    public async Task ShouldSortByPriorityFromUrgentToLowAndNewestFirstWithinOne()
    {
        // Arrange - reported in an order that is neither the expected one nor the alphabetical one
        var company = await api.CreateCompanyAsync();
        Task<Guid> Report(MaintenancePriority priority, int daysAgo) =>
            ReportAsync(company, $"{priority}", daysAgo, (r, at) =>
                r.ChangePriority(priority, company.Admin.Id, at)
            );
        var low = await Report(MaintenancePriority.Low, 1);
        var olderHigh = await Report(MaintenancePriority.High, 5);
        var medium = await Report(MaintenancePriority.Medium, 2);
        var urgent = await Report(MaintenancePriority.Urgent, 4);
        var newerHigh = await Report(MaintenancePriority.High, 3);

        // Act
        var ids = await IdsAsync<GetCompanyRequests.Response>(
            api.ClientFor(company.Admin),
            $"{ApiEndpoints.MyCompany.Requests}?sort=Priority",
            r => r.RequestId
        );

        // Assert
        Assert.Equal([urgent, newerHigh, olderHigh, medium, low], ids);
    }

    [Fact]
    public async Task ShouldAcceptTheLastDayThereIsAsTheEndOfTheRange()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var request = await ReportAsync(company, "Leak", 1);

        // Act
        var ids = await IdsAsync<GetCompanyRequests.Response>(
            api.ClientFor(company.Admin),
            $"{ApiEndpoints.MyCompany.Requests}?to=9999-12-31",
            r => r.RequestId
        );

        // Assert
        Assert.Equal([request], ids);
    }

    [Theory]
    [InlineData("Testing")]
    [InlineData("Development")]
    public async Task ShouldRefuseAnUnknownSortAsABadRequestInEveryEnvironment(string environment)
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        await using var host = api.WithWebHostBuilder(b => b.UseEnvironment(environment));
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = api.ClientFor(
            company.Admin
        ).DefaultRequestHeaders.Authorization;

        // Act
        var response = await client.GetAsync(
            $"{ApiEndpoints.MyCompany.Requests}?sort=Nope",
            TestContext.Current.CancellationToken
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ShouldSearchAndFilterTheResidentsAndTheTechniciansLists()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var leak = await ReportAsync(company, "Leak in the bathroom", 1, (r, at) =>
        {
            r.AssignTo(company.Technician.Id, company.Admin.Id, at);
            r.ChangePriority(MaintenancePriority.High, company.Admin.Id, at);
        });
        var door = await ReportAsync(company, "Door squeaks", 2, (r, at) =>
            r.AssignTo(company.Technician.Id, company.Admin.Id, at)
        );

        // Act + Assert - resident
        var resident = api.ClientFor(company.Resident);
        Guid R(ResidentRequestResponse r) => r.RequestId;
        Assert.Equal(
            [leak],
            await IdsAsync<ResidentRequestResponse>(
                resident,
                $"{ApiEndpoints.MyRequests.List}?search=bathroom",
                R
            )
        );
        Assert.Equal(
            [leak],
            await IdsAsync<ResidentRequestResponse>(
                resident,
                $"{ApiEndpoints.MyRequests.List}?priority=High",
                R
            )
        );
        Assert.Equal(
            [door, leak],
            await IdsAsync<ResidentRequestResponse>(
                resident,
                $"{ApiEndpoints.MyRequests.List}?sort=Oldest",
                R
            )
        );

        // Act + Assert - technician
        var technician = api.ClientFor(company.Technician);
        Guid T(GetAssignedRequests.Response r) => r.RequestId;
        Assert.Equal(
            [door],
            await IdsAsync<GetAssignedRequests.Response>(
                technician,
                $"{ApiEndpoints.MyTasks.List}?search=squeak",
                T
            )
        );
        Assert.Equal(
            [leak, door],
            await IdsAsync<GetAssignedRequests.Response>(
                technician,
                $"{ApiEndpoints.MyTasks.List}?search={company.Resident.FullName}",
                T
            )
        );
        Assert.Equal(
            [leak],
            await IdsAsync<GetAssignedRequests.Response>(
                technician,
                $"{ApiEndpoints.MyTasks.List}?priority=High",
                T
            )
        );
    }
}
