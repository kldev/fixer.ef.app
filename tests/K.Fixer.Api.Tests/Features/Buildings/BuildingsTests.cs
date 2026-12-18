using System.Net;
using K.Fixer.Api.Common.Paging;
using K.Fixer.Api.Features.Buildings;
using K.Fixer.Api.Tests.Infrastructure;

namespace K.Fixer.Api.Tests.Features.Buildings;

[Collection(ApiCollection.Name)]
public sealed class BuildingsTests(ApiFactory api)
{
    private static BuildingRequest NewBuilding() =>
        new(TestData.Unique("Building"), "10 Main Street, Kraków");

    [Fact]
    public async Task ShouldRegisterBuildingForAnyCompanyAsPlatformAdmin()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var client = api.ClientFor(TestData.PlatformAdmin);
        var request = NewBuilding();

        // Act
        var response = await client.PostJsonAsync(
            ApiEndpoints.Companies.BuildingsOf(company.CompanyId),
            request
        );

        // Assert
        var created = await response.ReadAsync<BuildingResponse>(HttpStatusCode.Created);
        Assert.Equal(
            ApiEndpoints.Companies.BuildingOf(company.CompanyId, created.BuildingId),
            response.Headers.Location?.OriginalString
        );
        var page = await client.GetJsonAsync<PageResponse<BuildingResponse>>(
            $"{ApiEndpoints.Companies.BuildingsOf(company.CompanyId)}?search={Uri.EscapeDataString(request.Name)}"
        );
        Assert.Equal([created], page!.Items);
    }

    [Fact]
    public async Task ShouldReturnNotFoundForBuildingsOfUnknownCompany()
    {
        // Act
        var response = await api.ClientFor(TestData.PlatformAdmin)
            .PostJsonAsync(ApiEndpoints.Companies.BuildingsOf(Guid.NewGuid()), NewBuilding());

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ShouldLetCompanyAdminManageOnlyOwnBuildings()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var other = await api.CreateCompanyAsync();
        var client = api.ClientFor(company.Admin);

        // Act
        var list = await client.GetJsonAsync<PageResponse<BuildingResponse>>(
            ApiEndpoints.MyCompany.Buildings
        );
        var foreignUpdate = await client.PutJsonAsync(
            ApiEndpoints.MyCompany.BuildingById(other.BuildingId),
            NewBuilding()
        );
        var ownUpdate = await client.PutJsonAsync(
            ApiEndpoints.MyCompany.BuildingById(company.BuildingId),
            NewBuilding()
        );

        // Assert
        Assert.Equal([company.BuildingId], list!.Items.Select(b => b.BuildingId));
        Assert.Equal(HttpStatusCode.NotFound, foreignUpdate.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ownUpdate.StatusCode);
    }

    [Fact]
    public async Task ShouldRefuseSecondBuildingWithTheSameNameInACompany()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var other = await api.CreateCompanyAsync();
        var name = TestData.Unique("Tower");
        await api.AddBuildingAsync(company, name);

        // Act
        var duplicate = await api.ClientFor(company.Admin)
            .PostJsonAsync(ApiEndpoints.MyCompany.Buildings, NewBuilding() with { Name = name });
        var otherCompany = await api.ClientFor(other.Admin)
            .PostJsonAsync(ApiEndpoints.MyCompany.Buildings, NewBuilding() with { Name = name });

        // Assert
        await duplicate.AssertConflictAsync("building.name-taken");
        Assert.Equal(HttpStatusCode.Created, otherCompany.StatusCode);
    }

    [Fact]
    public async Task ShouldRecordWhoChangedTheBuilding()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();

        // Act
        await api.ClientFor(company.Admin)
            .PutJsonAsync(ApiEndpoints.MyCompany.BuildingById(company.BuildingId), NewBuilding());

        // Assert
        var building = await api.InDbAsync(db =>
            Task.FromResult(db.Buildings.Single(b => b.Gid == company.BuildingId))
        );
        Assert.Equal(company.Admin.Id, building.ModifiedByUserId);
        Assert.Equal(api.Clock.GetUtcNow(), building.ModifiedAt);
    }

    [Fact]
    public async Task ShouldRejectInvalidBuilding()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();

        // Act
        var response = await api.ClientFor(company.Admin)
            .PostJsonAsync(
                ApiEndpoints.MyCompany.Buildings,
                new BuildingRequest("", new string('a', 201))
            );

        // Assert
        await response.AssertValidationErrorAsync(
            nameof(BuildingRequest.Name),
            nameof(BuildingRequest.Address)
        );
    }

    [Fact]
    public async Task ShouldKeepCompanyBuildingsFromOtherRoles()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();

        // Act
        var asResident = await api.ClientFor(company.Resident)
            .GetAsync(ApiEndpoints.MyCompany.Buildings, TestContext.Current.CancellationToken);
        var asPlatform = await api.ClientFor(TestData.PlatformAdmin)
            .GetAsync(ApiEndpoints.MyCompany.Buildings, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, asResident.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, asPlatform.StatusCode);
    }
}
