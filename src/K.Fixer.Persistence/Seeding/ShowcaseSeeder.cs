using K.Fixer.Domain.Buildings;
using K.Fixer.Domain.Companies;
using K.Fixer.Domain.Users;
using K.Fixer.Persistence.Seeding.FixedValue;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Persistence.Seeding;

/// <summary>
/// Demo data for a local or showcase environment: two platform admins, ten named companies and 150 generated ones,
/// each with 1 to 10 buildings and its own staff and residents (Acme with fixed ones - the demo accounts), and
/// maintenance requests at every stage of their life cycle. Every generator uses a fixed seed, so two databases seeded the same day look the same. Companies and
/// people are added only to an empty company table, requests only to an empty request table - so a database
/// seeded before the requests existed gets them on the next run.
/// </summary>
public static class ShowcaseSeeder
{
    /// <summary>BCrypt hash of "fixer777" - the password of every demo account.</summary>
    internal const string DemoPasswordHash =
        "$2a$12$7eIE62SbQJYX6hwbVhy4JOQLO4ZbsbotCpKt7HE3gwz1LSKy4CwCu";

    /// <summary>How many maintenance requests the showcase gets unless the caller says otherwise.</summary>
    public const int DefaultMaintenanceRequests = 5000;

    public static async Task SeedAsync(
        AppDbContext db,
        DateTimeOffset now,
        int maintenanceRequests,
        CancellationToken ct
    )
    {
        if (!await db.AdminUsers.AnyAsync(ct))
            db.AdminUsers.AddRange(
                AdminUser.Create("admin", DemoPasswordHash, "Admin User", FixedUserGuids.Admin),
                AdminUser.Create("support", DemoPasswordHash, "Support Desk")
            );

        if (await db.Companies.IgnoreQueryFilters().AnyAsync(ct))
            await db.SaveChangesAsync(ct);
        else
            await SeedCompaniesAsync(db, now, ct);

        await MaintenanceRequestSeeder.SeedAsync(db, maintenanceRequests, now, ct);
    }

    private static async Task SeedCompaniesAsync(
        AppDbContext db,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var companies = FixedCompanies(now).Concat(GeneratedCompanies(now)).ToList();
        db.Companies.AddRange(companies);
        await db.SaveChangesAsync(ct);

        var acme = companies.Single(c => c.Gid == CompanyGuids.Acme);
        await SeedAcmeAsync(db, acme, now, ct);

        await CompanyStaffSeeder.SeedAsync(db, companies.Where(c => c != acme).ToList(), now, ct);
    }

    private static IEnumerable<Company> FixedCompanies(DateTimeOffset now)
    {
        (Guid Gid, string Name, string TaxId, string Email, string Phone)[] fixedCompanies =
        [
            (
                CompanyGuids.Acme,
                "Acme Corporation",
                "1111111111",
                "contact@acme.com",
                "+48 100 000 001"
            ),
            (
                CompanyGuids.GlobalTech,
                "GlobalTech Solutions",
                "2222222222",
                "info@globaltech.com",
                "+48 100 000 002"
            ),
            (
                CompanyGuids.NovaSoft,
                "NovaSoft Systems",
                "3333333333",
                "hello@novasoft.com",
                "+48 100 000 003"
            ),
            (
                CompanyGuids.SkyLine,
                "SkyLine Industries",
                "4444444444",
                "office@skyline.com",
                "+48 100 000 004"
            ),
            (
                CompanyGuids.BlueWave,
                "BlueWave Logistics",
                "5555555555",
                "contact@bluewave.com",
                "+48 100 000 005"
            ),
            (
                CompanyGuids.IronForge,
                "IronForge Manufacturing",
                "6666666666",
                "info@ironforge.com",
                "+48 100 000 006"
            ),
            (
                CompanyGuids.PineCrest,
                "PineCrest Consulting",
                "7777777777",
                "office@pinecrest.com",
                "+48 100 000 007"
            ),
            (
                CompanyGuids.RedStone,
                "RedStone Energy",
                "8888888888",
                "contact@redstone.com",
                "+48 100 000 008"
            ),
            (
                CompanyGuids.SilverPeak,
                "SilverPeak Finance",
                "9999999999",
                "info@silverpeak.com",
                "+48 100 000 009"
            ),
            (
                CompanyGuids.CedarPoint,
                "CedarPoint Media",
                "1010101010",
                "hello@cedarpoint.com",
                "+48 100 000 010"
            ),
        ];

        return fixedCompanies.Select(c =>
            Company.Register(new CompanyDetails(c.Name, c.TaxId, c.Email, c.Phone), now, c.Gid)
        );
    }

    private static IEnumerable<Company> GeneratedCompanies(DateTimeOffset now)
    {
        string[] prefixes =
        [
            "Alpha",
            "Beta",
            "Delta",
            "Sigma",
            "Omega",
            "Vertex",
            "Apex",
            "Prime",
            "Nova",
            "Titan",
            "Orion",
            "Atlas",
            "Zenith",
            "Vortex",
            "Stellar",
            "Fusion",
            "Quantum",
            "Nexus",
            "Pulse",
            "Helix",
            "Cobalt",
            "Ember",
            "Frost",
            "Gale",
            "Harbor",
            "Ignite",
            "Jade",
            "Krypton",
            "Lunar",
            "Magnum",
            "Neon",
            "Obsidian",
            "Phoenix",
            "Quasar",
            "Radiant",
            "Solar",
            "Thunder",
            "Ultra",
            "Vapor",
            "Wolff",
        ];
        string[] suffixes =
        [
            "Systems",
            "Solutions",
            "Technologies",
            "Group",
            "Services",
            "Industries",
            "Dynamics",
            "Labs",
            "Ventures",
            "Partners",
            "Corp",
            "Digital",
            "Engineering",
            "Consulting",
            "Logistics",
            "Analytics",
            "Capital",
            "Collective",
            "Creations",
            "Enterprises",
            "Forge",
            "Global",
            "Holdings",
            "Innovations",
            "Interactive",
            "Media",
            "Networks",
            "Operations",
            "Platforms",
            "Studio",
        ];
        string[] domains = ["com", "pl", "eu", "io", "net"];

        var random = new Random(12345);
        var names = new HashSet<string>();
        var taxIds = new HashSet<string>();

        while (names.Count < 150)
        {
            var prefix = prefixes[random.Next(prefixes.Length)];
            var suffix = suffixes[random.Next(suffixes.Length)];
            var name = $"{prefix} {suffix}";
            var taxId = random.Next(1_000_000_000, int.MaxValue).ToString();
            if (!names.Add(name) || !taxIds.Add(taxId))
                continue;

            var email =
                random.Next(100) < 80
                    ? $"contact@{prefix.ToLowerInvariant()}{suffix.ToLowerInvariant()}.{domains[random.Next(domains.Length)]}"
                    : null;
            var phone =
                random.Next(100) < 60
                    ? $"+48 {random.Next(100, 999)} {random.Next(100, 999)} {random.Next(100, 999)}"
                    : null;

            var company = Company.Register(new CompanyDetails(name, taxId, email, phone), now);
            if (random.Next(100) >= 90)
                company.Deactivate(now);

            yield return company;
        }
    }

    private static async Task SeedAcmeAsync(
        AppDbContext db,
        Company acme,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        (
            Guid Gid,
            string Name,
            string Address,
            string ResidentEmail,
            string ResidentName
        )[] acmeBuildings =
        [
            (
                BuildingGuids.AcmeMainOffice,
                "Main Office",
                "1 Acme Plaza, Warsaw",
                "daniel@cme.com",
                "Daniel Silver"
            ),
            (
                BuildingGuids.AcmeWarehouseA,
                "Warehouse A",
                "12 Logistics Park, Łódź",
                "m.green@cme.com",
                "Michael Green"
            ),
            (
                BuildingGuids.AcmeWarehouseB,
                "Warehouse B",
                "34 Logistics Park, Łódź",
                "s.white@cme.com",
                "Sarah White"
            ),
            (
                BuildingGuids.AcmeTechCenter,
                "Tech Center",
                "5 Innovation Blvd, Kraków",
                "r.black@cme.com",
                "Robert Black"
            ),
            (
                BuildingGuids.AcmeSalesHub,
                "Sales Hub",
                "78 Commerce St, Gdańsk",
                "e.brown@cme.com",
                "Emma Brown"
            ),
        ];

        var buildings = acmeBuildings
            .Select(b => Building.Register(acme.Id, b.Name, b.Address, now, b.Gid))
            .ToList();
        db.Buildings.AddRange(buildings);

        db.Users.AddRange(
            User.Create(
                acme.Id,
                "victoria@cme.com",
                "Victoria Gold",
                DemoPasswordHash,
                UserRole.CompanyAdmin,
                now
            ),
            User.Create(
                acme.Id,
                "anna@cme.com",
                "Anna Bronze",
                DemoPasswordHash,
                UserRole.Technician,
                now
            )
        );
        await db.SaveChangesAsync(ct);

        for (var i = 0; i < acmeBuildings.Length; i++)
        {
            var (_, _, _, email, fullName) = acmeBuildings[i];
            var resident = User.Create(
                acme.Id,
                email,
                fullName,
                DemoPasswordHash,
                UserRole.Resident,
                now
            );

            // Daniel has history: two earlier stays in the main office before the current one.
            if (i == 0)
            {
                resident.MoveInto(buildings[i].Id, now.AddDays(-120), now.AddDays(-80), now);
                resident.MoveInto(buildings[i].Id, now.AddDays(-70), now.AddDays(-15), now);
            }

            resident.MoveInto(buildings[i].Id, now.AddDays(-10 - (i * 7)), to: null, now);
            db.Users.Add(resident);
        }

        await db.SaveChangesAsync(ct);
    }
}
