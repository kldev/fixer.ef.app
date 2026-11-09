using K.Fixer.Domain.Buildings;
using K.Fixer.Domain.Companies;
using K.Fixer.Domain.Users;

namespace K.Fixer.Persistence.Seeding;

/// <summary>
/// Buildings and people of every company but Acme: 1 to 10 buildings, a company admin (sometimes two), one
/// technician per four buildings (at least one), up to three residents per building - some moved between buildings,
/// some moved out, a few locked or deactivated. E-mails are &lt;first&gt;.&lt;last&gt;@&lt;company&gt;.com. Fixed seed.
/// </summary>
internal static class CompanyStaffSeeder
{
    private static readonly string[] BuildingNames =
    [
        "North Tower",
        "South Tower",
        "Riverside House",
        "Park View",
        "Old Mill",
        "Harbour Point",
        "Linden Court",
        "Maple Residence",
        "City Gate",
        "Garden Block A",
        "Garden Block B",
        "Station Square",
        "Hill Top",
        "Lake House",
        "Market Hall",
    ];

    private static readonly string[] Streets =
    [
        "Long St",
        "Green Ave",
        "River Rd",
        "Oak Lane",
        "Main St",
        "Station Rd",
        "Park Blvd",
        "Castle St",
    ];

    private static readonly string[] Cities =
    [
        "Warsaw",
        "Kraków",
        "Łódź",
        "Wrocław",
        "Poznań",
        "Gdańsk",
        "Lublin",
        "Katowice",
    ];

    private static readonly string[] FirstNames =
    [
        "Anna",
        "Bob",
        "Caroline",
        "Dave",
        "Duncan",
        "Eva",
        "Frank",
        "Grace",
        "Henry",
        "Iris",
        "Joe",
        "Justine",
        "Kate",
        "Leo",
        "Maria",
        "Nina",
        "Oscar",
        "Paul",
        "Rose",
        "Tom",
        "Vera",
    ];

    private static readonly string[] LastNames =
    [
        "Smith",
        "Jones",
        "Williams",
        "Johnson",
        "Taylor",
        "Brown",
        "Wilson",
        "Moore",
        "Clark",
        "Hall",
        "Young",
        "King",
        "Star",
        "Nowak",
        "Kowalski",
    ];

    public static async Task SeedAsync(
        AppDbContext db,
        IReadOnlyList<Company> companies,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var random = new Random(67891);

        var buildings = companies.ToDictionary(c => c, c => NewBuildings(c, random, now));
        db.Buildings.AddRange(buildings.Values.SelectMany(b => b));
        await db.SaveChangesAsync(ct);

        foreach (var (company, companyBuildings) in buildings)
            db.Users.AddRange(NewPeople(company, companyBuildings, random, now));
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
    }

    private static List<Building> NewBuildings(Company company, Random random, DateTimeOffset now)
    {
        var count = random.Next(1, 11);
        var city = Cities[random.Next(Cities.Length)];
        return BuildingNames
            .OrderBy(_ => random.Next())
            .Take(count)
            .Select(name =>
                Building.Register(
                    company.Id,
                    name,
                    $"{random.Next(1, 200)} {Streets[random.Next(Streets.Length)]}, {city}",
                    now
                )
            )
            .ToList();
    }

    private static IEnumerable<User> NewPeople(
        Company company,
        List<Building> buildings,
        Random random,
        DateTimeOffset now
    )
    {
        var domain = new string(
            company.Name.Where(char.IsLetterOrDigit).ToArray()
        ).ToLowerInvariant();
        var emails = new HashSet<string>();

        User Person(UserRole role)
        {
            string first,
                last,
                email;
            var attempt = 0;
            do
            {
                first = FirstNames[random.Next(FirstNames.Length)];
                last = LastNames[random.Next(LastNames.Length)];
                var suffix = attempt++ < 3 ? "" : attempt.ToString();
                email = $"{first}.{last}{suffix}@{domain}.com".ToLowerInvariant();
            } while (!emails.Add(email));

            return User.Create(
                company.Id,
                email,
                $"{first} {last}",
                ShowcaseSeeder.DemoPasswordHash,
                role,
                now
            );
        }

        // The first admin always signs in; anyone after can be locked or deactivated.
        yield return Person(UserRole.CompanyAdmin);
        if (random.Next(100) < 20)
            yield return MaybeDisabled(Person(UserRole.CompanyAdmin), random, now);

        var technicians = Math.Max(1, (buildings.Count + 3) / 4);
        yield return Person(UserRole.Technician);
        for (var i = 1; i < technicians; i++)
            yield return MaybeDisabled(Person(UserRole.Technician), random, now);

        foreach (var building in buildings)
        {
            var residents = random.Next(100) < 10 ? 0 : random.Next(1, 4);
            for (var i = 0; i < residents; i++)
            {
                var resident = Person(UserRole.Resident);
                var since = now.AddDays(-random.Next(30, 365));
                var roll = random.Next(100);

                if (roll < 15 && buildings.Count > 1)
                {
                    // Moved here from another building of the company.
                    var before = buildings[(buildings.IndexOf(building) + 1) % buildings.Count];
                    resident.MoveInto(before.Id, since.AddDays(-random.Next(60, 300)), since, now);
                    resident.MoveInto(building.Id, since, to: null, now);
                }
                else if (roll < 22)
                {
                    // Moved out: history only, no current building.
                    resident.MoveInto(building.Id, since, now.AddDays(-random.Next(1, 25)), now);
                }
                else
                {
                    resident.MoveInto(building.Id, since, to: null, now);
                }

                yield return MaybeDisabled(resident, random, now);
            }
        }
    }

    private static User MaybeDisabled(User user, Random random, DateTimeOffset now)
    {
        var roll = random.Next(100);
        if (roll < 4)
            user.Lock(now);
        else if (roll < 8)
            user.Deactivate(now);
        return user;
    }
}
