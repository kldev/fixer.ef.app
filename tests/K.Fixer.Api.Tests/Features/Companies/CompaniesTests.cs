using System.Net;
using K.Fixer.Api.Common.Paging;
using K.Fixer.Api.Features.Companies;
using K.Fixer.Api.Tests.Infrastructure;
using K.Fixer.Domain.Users;

namespace K.Fixer.Api.Tests.Features.Companies;

[Collection(ApiCollection.Name)]
public sealed class CompaniesTests(ApiFactory api)
{
    private HttpClient Admin => api.ClientFor(TestData.PlatformAdmin);

    private static CompanyRequest NewCompany() =>
        new(
            TestData.Unique("Company"),
            TestData.UniqueTaxId(),
            "office@example.com",
            "+48 600 100 200"
        );

    [Fact]
    public async Task ShouldRegisterCompanyAndReturnItsLocation()
    {
        // Arrange
        var request = NewCompany();

        // Act
        var response = await Admin.PostJsonAsync(ApiEndpoints.Companies.Register, request);

        // Assert
        var created = await response.ReadAsync<CompanyResponse>(HttpStatusCode.Created);
        Assert.Equal(
            ApiEndpoints.Companies.ById(created.CompanyId),
            response.Headers.Location?.OriginalString
        );
        Assert.Equal(api.Clock.GetUtcNow(), created.CreatedAt);
        Assert.True(created.IsActive);

        var stored = await Admin.GetJsonAsync<CompanyResponse>(
            response.Headers.Location!.OriginalString
        );
        Assert.Equal(created, stored);
    }

    [Fact]
    public async Task ShouldRefuseDuplicateNameAndTaxId()
    {
        // Arrange
        var existing = await api.CreateCompanyAsync();
        var taxId = await api.InDbAsync(db =>
            Task.FromResult(db.Companies.Single(c => c.Id == existing.Id).TaxId)
        );

        // Act
        var sameName = await Admin.PostJsonAsync(
            ApiEndpoints.Companies.Register,
            NewCompany() with
            {
                Name = existing.Name,
            }
        );
        var sameTaxId = await Admin.PostJsonAsync(
            ApiEndpoints.Companies.Register,
            NewCompany() with
            {
                TaxId = taxId,
            }
        );

        // Assert
        await sameName.AssertConflictAsync("company.name-taken");
        await sameTaxId.AssertConflictAsync("company.tax-id-taken");
    }

    public static TheoryData<CompanyRequest, string> InvalidRequests =>
        new()
        {
            { NewCompany() with { Name = "" }, nameof(CompanyRequest.Name) },
            { NewCompany() with { TaxId = new string('1', 21) }, nameof(CompanyRequest.TaxId) },
            {
                NewCompany() with
                {
                    ContactEmail = "not-an-email",
                },
                nameof(CompanyRequest.ContactEmail)
            },
        };

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public async Task ShouldRejectInvalidCompany(CompanyRequest request, string field)
    {
        // Act
        var response = await Admin.PostJsonAsync(ApiEndpoints.Companies.Register, request);

        // Assert
        await response.AssertValidationErrorAsync(field);
    }

    [Fact]
    public async Task ShouldUpdateCompanyAndClearMissingContact()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var request = NewCompany() with { ContactPhone = null };

        // Act
        var response = await Admin.PutJsonAsync(
            ApiEndpoints.Companies.ById(company.CompanyId),
            request
        );

        // Assert
        var updated = await response.ReadAsync<CompanyResponse>();
        Assert.Equal(request.Name, updated.Name);
        Assert.Null(updated.ContactPhone);
    }

    [Fact]
    public async Task ShouldReturnNotFoundForUnknownCompany()
    {
        // Act
        var get = await Admin.GetAsync(
            ApiEndpoints.Companies.ById(Guid.NewGuid()),
            TestContext.Current.CancellationToken
        );
        var update = await Admin.PutJsonAsync(
            ApiEndpoints.Companies.ById(Guid.NewGuid()),
            NewCompany()
        );

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
    }

    [Fact]
    public async Task ShouldFindCompanyByPartOfTaxIdIgnoringWildcards()
    {
        // Arrange
        var request = NewCompany();
        await Admin.PostJsonAsync(ApiEndpoints.Companies.Register, request);

        // Act
        var found = await Admin.GetJsonAsync<PageResponse<CompanyResponse>>(
            $"{ApiEndpoints.Companies.List}?search={request.TaxId[2..8]}&pageSize=100"
        );
        var wildcard = await Admin.GetJsonAsync<PageResponse<CompanyResponse>>(
            $"{ApiEndpoints.Companies.List}?search=%25"
        );

        // Assert
        Assert.Contains(found!.Items, c => c.Name == request.Name);
        Assert.DoesNotContain(wildcard!.Items, c => c.Name == request.Name);
    }

    [Fact]
    public async Task ShouldRejectPageSizeOutOfRange()
    {
        // Act
        var response = await Admin.GetAsync(
            $"{ApiEndpoints.Companies.List}?pageSize=1000",
            TestContext.Current.CancellationToken
        );

        // Assert
        await response.AssertValidationErrorAsync("PageSize");
    }

    [Fact]
    public async Task ShouldKeepCompaniesForThePlatformAdmin()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();

        // Act
        var asCompanyAdmin = await api.ClientFor(company.Admin)
            .GetAsync(ApiEndpoints.Companies.List, TestContext.Current.CancellationToken);
        var anonymous = await api.CreateClient()
            .GetAsync(ApiEndpoints.Companies.List, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, asCompanyAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task ShouldListTechniciansOfTheCompanyOnly()
    {
        // Arrange
        var company = await api.CreateCompanyAsync();
        var other = await api.CreateCompanyAsync();
        var locked = await api.AddUserAsync(company, UserRole.Technician, u =>
            u.Lock(api.Clock.GetUtcNow())
        );

        // Act
        var forPlatform = await Admin.GetJsonAsync<List<GetTechnicians.Response>>(
            ApiEndpoints.Companies.TechniciansOf(company.CompanyId)
        );
        var forCompanyAdmin = await api.ClientFor(company.Admin)
            .GetJsonAsync<List<GetTechnicians.Response>>(ApiEndpoints.MyCompany.Technicians);

        // Assert
        Assert.Equal(forPlatform, forCompanyAdmin);
        Assert.Equal(
            [company.Technician.UserId, locked.UserId],
            forPlatform!.Select(t => t.TechnicianId).Order()
        );
        Assert.False(forPlatform!.Single(t => t.TechnicianId == locked.UserId).IsActive);
        Assert.DoesNotContain(forPlatform!, t => t.TechnicianId == other.Technician.UserId);
    }
}
