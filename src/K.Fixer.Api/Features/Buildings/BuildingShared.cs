using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using K.Fixer.Domain;
using K.Fixer.Domain.Buildings;
using K.Fixer.Persistence;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Api.Features.Buildings;

/// <summary>Body of register and update.</summary>
public sealed record BuildingRequest(
    [property: Description("Unique within the company.")]
    [Required, MaxLength(Building.NameMaxLength)]
        string Name,
    [Required, MaxLength(Building.AddressMaxLength)] string Address
);

public sealed record BuildingResponse(
    Guid BuildingId,
    string Name,
    string Address,
    bool IsActive,
    DateTimeOffset CreatedAt
)
{
    internal static readonly Expression<Func<Building, BuildingResponse>> Projection =
        b => new BuildingResponse(b.Gid, b.Name, b.Address, b.IsActive, b.CreatedAt);

    private static readonly Func<Building, BuildingResponse> Map = Projection.Compile();

    internal static BuildingResponse From(Building building) => Map(building);
}

internal static class BuildingQueries
{
    public static Task<long?> FindCompanyIdAsync(
        this AppDbContext db,
        Guid companyId,
        CancellationToken ct
    ) =>
        db
            .Companies.Where(c => c.Gid == companyId)
            .Select(c => (long?)c.Id)
            .SingleOrDefaultAsync(ct);

    public static async Task EnsureNameFreeAsync(
        this AppDbContext db,
        long companyId,
        string name,
        long? exceptBuildingId,
        CancellationToken ct
    )
    {
        var trimmed = name.Trim();
        var taken = await db
            .Buildings.IgnoreQueryFilters()
            .AnyAsync(
                b => b.CompanyId == companyId && b.Name == trimmed && b.Id != exceptBuildingId,
                ct
            );

        if (taken)
            throw new DomainException(
                "building.name-taken",
                $"The company already has a building named '{trimmed}'."
            );
    }
}
