using CitizenTracker.Web.Models;
using CitizenTracker.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CitizenTracker.Web.Data;

// Runs at startup. Brings the database up to date and fills an empty database with
// fictional demo data, so the app looks real straight after "dotnet run".
// Every name, number and email here is made up.
public static class SeedData
{
    // Demo accounts for trying the app. These are test credentials for fictional users only
    // and are also listed in the README. Never use real passwords here.
    public const string DemoPassword = "Demo@12345";
    public const string StaffEmail = "staff@demo.test";
    public const string StaffName = "Demo Staff Officer";
    public const string CitizenEmail = "citizen@demo.test";
    public const string CitizenName = "Demo Citizen";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();

        // Creates the database file if needed and applies any migrations not yet applied.
        // This is why a fresh clone needs no manual database setup.
        await db.Database.MigrateAsync();

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { Roles.Staff, Roles.Citizen })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var userManager = services.GetRequiredService<UserManager<AppUser>>();
        await EnsureUserAsync(userManager, StaffEmail, StaffName, null, Roles.Staff);
        var demoCitizen = await EnsureUserAsync(userManager, CitizenEmail, CitizenName, "0820000001", Roles.Citizen);

        // Only seed requests into an empty database, so restarting never duplicates them.
        if (await db.ServiceRequests.AnyAsync())
        {
            return;
        }

        var requests = new List<ServiceRequest>
        {
            Make(CitizenName, "0820000001", CitizenEmail, demoCitizen.Id, RequestCategory.Pothole,
                "Large pothole in the left lane. Cars are swerving into oncoming traffic to avoid it.",
                "12 Jacaranda Street, Halfway House, Midrand", 77, RequestStatus.Resolved, 26,
                "Roads Team B", "Pothole filled and the patch resurfaced."),

            Make("Thabo Mokoena", "0820000002", "thabo.m@example.com", null, RequestCategory.WaterLeak,
                "Water pipe burst under the pavement. Clean water has been running down the street since this morning.",
                "Corner of Bluegum Avenue and 3rd Road, Kyalami", 132, RequestStatus.Resolved, 21,
                "Water Team 1", "Burst pipe replaced and water supply restored."),

            Make("Ayesha Patel", "0820000003", null, null, RequestCategory.RefuseNotCollected,
                "Bags of rubbish dumped next to the park entrance. The pile keeps growing and smells bad.",
                "Park entrance on Karee Street, Erand Gardens", 78, RequestStatus.Resolved, 15,
                "Waste Team South", "Area cleared and two extra bins installed."),

            Make(CitizenName, "0820000001", CitizenEmail, demoCitizen.Id, RequestCategory.BrokenStreetlight,
                "Three streetlights in a row are not working. The road is completely dark at night.",
                "Outside 45 Protea Road, Vorna Valley", 78, RequestStatus.InProgress, 12,
                "Electrical Team A"),

            Make("Johan van Wyk", "0820000004", "johan.vw@example.com", null, RequestCategory.PowerOutage,
                "No electricity in the whole block since 18:00 yesterday. Neighbours on the next street have power.",
                "Willow Crescent, Noordwyk", 94, RequestStatus.InProgress, 6,
                "Electrical Team B"),

            Make("Nomvula Khumalo", "0820000005", null, null, RequestCategory.RefuseNotCollected,
                "Bins on our street have not been collected for two weeks.",
                "Marula Lane, Carlswald", 93, RequestStatus.Assigned, 8,
                "Waste Team North"),

            Make(CitizenName, "0820000001", CitizenEmail, demoCitizen.Id, RequestCategory.Pothole,
                "Deep pothole at the taxi rank entrance. Taxis are driving on the pavement to get around it.",
                "Taxi rank entrance, Old Main Road, Midrand", 77, RequestStatus.Assigned, 4,
                "Roads Team A"),

            Make("Pieter Botha", "0820000006", "pieter.b@example.com", null, RequestCategory.WaterLeak,
                "Water meter on the pavement is leaking. Small leak but it never stops.",
                "8 Acacia Close, Halfway Gardens", 132, RequestStatus.Submitted, 3),

            Make("Zanele Sithole", "0820000007", null, null, RequestCategory.BrokenStreetlight,
                "Streetlight flickers on and off all night outside the primary school.",
                "Opposite the primary school on Fig Tree Drive, Glen Austin", 94, RequestStatus.Submitted, 2),

            Make("Kagiso Molefe", "0820000008", "kagiso.m@example.com", null, RequestCategory.Other,
                "A large tree branch fell in the storm and is blocking half of the road.",
                "Syringa Avenue, Midridge Park", 93, RequestStatus.Submitted, 1),
        };

        // Insert first so every request gets its Id, then build the reference numbers from the Ids.
        db.ServiceRequests.AddRange(requests);
        await db.SaveChangesAsync();

        foreach (var request in requests)
        {
            request.ReferenceNumber = RequestService.FormatReference(SaTime.FromUtc(request.CreatedAt).Year, request.Id);
        }
        await db.SaveChangesAsync();
    }

    private static async Task<AppUser> EnsureUserAsync(UserManager<AppUser> userManager, string email, string fullName, string? phone, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new AppUser { UserName = email, Email = email, FullName = fullName, PhoneNumber = phone };
            var result = await userManager.CreateAsync(user, DemoPassword);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException("Could not create demo user: " +
                    string.Join(" ", result.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    // Builds one request with a believable history that ends at finalStatus.
    // A Resolved request gets 4 history rows: Submitted, Assigned, In progress, Resolved.
    private static ServiceRequest Make(
        string name, string phone, string? email, string? userId, RequestCategory category,
        string description, string location, int? ward, RequestStatus finalStatus, int daysAgo,
        string? assignedTo = null, string? resolvedNote = null)
    {
        var created = DateTime.UtcNow.AddDays(-daysAgo).AddHours(-2);

        var request = new ServiceRequest
        {
            ReferenceNumber = "TMP-" + Guid.NewGuid().ToString("N")[..16],
            CitizenName = name,
            CitizenPhone = phone,
            CitizenEmail = email,
            CitizenUserId = userId,
            Category = category,
            Description = description,
            Location = location,
            Ward = ward,
            Status = finalStatus,
            AssignedTo = finalStatus >= RequestStatus.Assigned ? assignedTo : null,
            CreatedAt = created,
        };

        request.History.Add(new StatusHistory
        {
            FromStatus = null,
            ToStatus = RequestStatus.Submitted,
            ChangedBy = "Citizen",
            ChangedAt = created,
            Note = "Request submitted.",
        });

        var steps = new (RequestStatus Status, string? Note)[]
        {
            (RequestStatus.Assigned, $"Assigned to {assignedTo}."),
            (RequestStatus.InProgress, "Team on site and working on it."),
            (RequestStatus.Resolved, resolvedNote),
        };

        var previous = RequestStatus.Submitted;
        var time = created;
        foreach (var step in steps)
        {
            if (step.Status > finalStatus)
            {
                break;
            }

            // Space each change out by 20 hours. The smallest daysAgo with steps keeps every date in the past.
            time = time.AddHours(20);
            request.History.Add(new StatusHistory
            {
                FromStatus = previous,
                ToStatus = step.Status,
                ChangedBy = StaffName,
                ChangedAt = time,
                Note = step.Note,
            });
            previous = step.Status;
        }

        request.UpdatedAt = time;
        return request;
    }
}
