using K.Fixer.Domain.Maintenance;
using K.Fixer.Domain.Users;
using K.Fixer.Persistence.Seeding.FixedValue;
using Microsoft.EntityFrameworkCore;

namespace K.Fixer.Persistence.Seeding;

/// <summary>
/// Maintenance requests for the showcase, in every company with residents: reported by its residents in the building they lived in at the
/// time, and moved through the domain methods (assign, start, complete, close, reopen, cancel), so status, history,
/// dates and the assigned technician are as the API would leave them. Fixed seed: the same rows every time.
/// </summary>
internal static class MaintenanceRequestSeeder
{
    private const int BatchSize = 500;

    private static readonly (string Title, string Description)[] Issues =
    [
        ("Leaking tap", "Water drips from the tap even when it is fully closed."),
        ("Blocked drain", "The sink drains very slowly and smells."),
        ("No hot water", "Only cold water comes out of every tap since this morning."),
        ("Radiator cold", "The radiator stays cold although the valve is open."),
        ("Broken window handle", "The handle turns but the window does not lock."),
        ("Door does not close", "The entrance door sticks and has to be pushed hard to close."),
        ("Lift out of order", "The lift stops between floors and shows an error."),
        ("Flickering light", "The ceiling light flickers all the time."),
        ("Power socket dead", "One of the sockets gives no power; the fuse is fine."),
        ("Mould on the wall", "Dark patches of mould appeared in the corner near the window."),
        ("Intercom silent", "Visitors can call, but there is no sound on our side."),
        ("Ventilation noise", "The bathroom fan makes a loud rattling noise."),
        (
            "Water stain on ceiling",
            "A brown stain is growing on the ceiling, probably from the flat above."
        ),
        ("Stairwell light off", "The light on the staircase does not switch on."),
        ("Garage gate stuck", "The garage gate stops halfway and goes back up."),
        ("Toilet keeps running", "The cistern refills all the time."),
        ("Cracked tile", "A floor tile is cracked and moves when stepped on."),
        ("Smoke detector beeping", "The smoke detector beeps every minute."),
        ("Mailbox lock broken", "The key turns freely and the mailbox does not open."),
        ("Air conditioning leaks", "Water drips from the indoor unit onto the floor."),
    ];

    private static readonly string[] Places =
    [
        "kitchen",
        "bathroom",
        "living room",
        "bedroom",
        "hallway",
        "staircase",
        "basement",
        "garage",
        "office",
        "meeting room",
    ];

    private static readonly string[] ResolutionNotes =
    [
        "Replaced the faulty part and tested it.",
        "Cleaned and adjusted; works as expected now.",
        "Fixed on site, no further action needed.",
        "Temporary fix in place; the spare part is ordered.",
        "Sealed the leak and checked the surroundings.",
    ];

    public static async Task SeedAsync(
        AppDbContext db,
        int count,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        if (count <= 0 || await db.MaintenanceRequests.IgnoreQueryFilters().AnyAsync(ct))
            return;

        // Who can act for each company: active admins and technicians who can sign in.
        var staff = (
            await db
                .Users.AsNoTracking()
                .Where(u =>
                    u.IsActive
                    && !u.IsLocked
                    && (u.Role == UserRole.CompanyAdmin || u.Role == UserRole.Technician)
                )
                .Select(u => new
                {
                    u.Id,
                    u.CompanyId,
                    u.Role,
                })
                .ToListAsync(ct)
        ).GroupBy(u => u.CompanyId).ToDictionary(g => g.Key, g => new Staff(g.Where(u => u.Role == UserRole.CompanyAdmin).Select(u => u.Id).ToArray(), g.Where(u => u.Role == UserRole.Technician).Select(u => u.Id).ToArray()));

        // Every stay of every resident: a request is reported from the building the resident lived in then.
        var stays = (
            await db
                .Users.AsNoTracking()
                .Where(u => u.Role == UserRole.Resident)
                .SelectMany(u =>
                    u.BuildingAssignments.Select(a => new Stay(
                        u.CompanyId,
                        u.Id,
                        a.BuildingId,
                        a.FromDate,
                        a.ToDate
                    ))
                )
                .ToListAsync(ct)
        )
            .Where(s =>
                staff.TryGetValue(s.CompanyId, out var x)
                && x.Admins.Length > 0
                && x.Technicians.Length > 0
            )
            .ToList();

        var acmeId = await db
            .Companies.Where(c => c.Gid == CompanyGuids.Acme)
            .Select(c => (long?)c.Id)
            .SingleOrDefaultAsync(ct);
        var acmeStays = stays.Where(s => s.CompanyId == acmeId).ToList();
        var otherStays = stays.Where(s => s.CompanyId != acmeId).ToList();

        // A fifth of the requests in Acme (the demo accounts' company), the rest across all other companies.
        var acmeCount =
            otherStays.Count == 0 ? count
            : acmeStays.Count == 0 ? 0
            : count / 5;

        var random = new Random(24680);
        for (var i = 0; i < count; i++)
        {
            var pool = i < acmeCount ? acmeStays : otherStays;
            if (pool.Count == 0)
                break;

            var stay = pool[random.Next(pool.Count)];
            db.MaintenanceRequests.Add(NewRequest(random, stay, staff[stay.CompanyId], now));

            if ((i + 1) % BatchSize != 0 && i + 1 != count)
                continue;

            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
        }

        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
    }

    private sealed record Staff(long[] Admins, long[] Technicians);

    private sealed record Stay(
        long CompanyId,
        long ResidentId,
        long BuildingId,
        DateTimeOffset From,
        DateTimeOffset? To
    );

    private static MaintenanceRequest NewRequest(
        Random random,
        Stay stay,
        Staff staff,
        DateTimeOffset now
    )
    {
        var end = stay.To is { } to && to < now ? to : now;
        var t = stay.From + (end - stay.From) * random.NextDouble();

        var (title, description) = Issues[random.Next(Issues.Length)];
        var place = Places[random.Next(Places.Length)];
        var request = MaintenanceRequest.Report(
            stay.BuildingId,
            stay.ResidentId,
            $"{title} - {place}",
            description,
            t
        );

        var admin = staff.Admins[random.Next(staff.Admins.Length)];
        var technician = staff.Technicians[random.Next(staff.Technicians.Length)];

        // Each step happens up to three days after the previous one, never after now.
        DateTimeOffset Next() => t = Min(t + TimeSpan.FromMinutes(random.Next(30, 72 * 60)), now);

        // Roughly: 15% New, 10% withdrawn, 15% Assigned, 15% InProgress, 15% Completed, 20% Closed,
        // 5% Reopened (some started again), 5% cancelled by the company along the way.
        var roll = random.Next(100);
        if (roll < 15)
            return request;

        if (random.Next(100) < 70)
            request.ChangePriority((MaintenancePriority)random.Next(1, 5), admin, Next());

        if (roll < 25)
        {
            request.Withdraw(stay.ResidentId, Next());
            return request;
        }

        request.AssignTo(technician, admin, Next());
        if (roll < 40)
            return request;
        if (roll < 43)
        {
            request.Cancel(admin, Next());
            return request;
        }

        request.Start(technician, Next());
        if (roll < 55)
            return request;
        if (roll < 57)
        {
            request.Cancel(admin, Next());
            return request;
        }

        request.Complete(technician, ResolutionNotes[random.Next(ResolutionNotes.Length)], Next());
        if (roll < 72)
            return request;
        if (roll < 92)
        {
            request.Close(admin, Next());
            return request;
        }

        request.Reopen(admin, Next());
        if (roll < 96)
            request.Start(technician, Next());
        return request;
    }

    private static DateTimeOffset Min(DateTimeOffset a, DateTimeOffset b) => a < b ? a : b;
}
