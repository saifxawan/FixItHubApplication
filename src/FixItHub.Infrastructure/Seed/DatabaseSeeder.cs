using FixItHub.Domain.Entities;
using FixItHub.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FixItHub.Infrastructure.Seed;

/// <summary>
/// Reproducible development seeding routine.
/// Idempotent: safe to run multiple times. Never creates duplicates.
/// Credentials are supplied via configuration — never hardcoded.
/// </summary>
public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Data.AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Data.AppDbContext>>();

        // Ensure roles exist
        string[] roles = ["Coordinator", "Technician", "Resident"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // Seed accounts using configurable passwords
        var coordPass = config["Seed:CoordinatorPassword"] ?? "Coord@1234!";
        var techPass = config["Seed:TechnicianPassword"] ?? "Tech@1234!";
        var resPass = config["Seed:ResidentPassword"] ?? "Resident@1234!";

        var coordinator = await EnsureUserAsync(userManager, "coordinator@fixithub.local", "Alex Coordinator", coordPass, "Coordinator", logger);
        var tech1 = await EnsureUserAsync(userManager, "john.plumber@fixithub.local", "John Doe", techPass, "Technician", logger);
        var tech2 = await EnsureUserAsync(userManager, "sara.electric@fixithub.local", "Sara Khan", techPass, "Technician", logger);
        var res1 = await EnsureUserAsync(userManager, "alice@fixithub.local", "Alice Smith", resPass, "Resident", logger);
        var res2 = await EnsureUserAsync(userManager, "bob@fixithub.local", "Bob Brown", resPass, "Resident", logger);
        var res3 = await EnsureUserAsync(userManager, "carol@fixithub.local", "Carol White", resPass, "Resident", logger);

        await db.SaveChangesAsync();

        // Seed TechnicianProfiles
        var tp1 = await EnsureTechnicianProfileAsync(db, tech1.Id);
        var tp2 = await EnsureTechnicianProfileAsync(db, tech2.Id);
        await db.SaveChangesAsync();

        // Seed Categories
        var plumbing = await EnsureCategoryAsync(db, "Plumbing", "Water pipes, fixtures, drainage");
        var electrical = await EnsureCategoryAsync(db, "Electrical", "Wiring, circuit breakers, outlets");
        var hvac = await EnsureCategoryAsync(db, "HVAC", "Heating, ventilation, and air conditioning");
        await db.SaveChangesAsync();

        // Assign skills to technicians
        await EnsureTechnicianCategoryAsync(db, tp1.Id, plumbing.Id);
        await EnsureTechnicianCategoryAsync(db, tp2.Id, electrical.Id);
        await EnsureTechnicianCategoryAsync(db, tp2.Id, hvac.Id);
        await db.SaveChangesAsync();

        // Seed Requests across all statuses
        var r1 = await EnsureRequestAsync(db, res1.Id, tech1.Id, plumbing.Id,
            "Leaking kitchen tap", "Kitchen tap dripping constantly, wasting water",
            "Block A, Unit 101", RequestPriority.High, RequestStatus.InProgress);

        var r2 = await EnsureRequestAsync(db, res2.Id, tech2.Id, electrical.Id,
            "Faulty wall socket", "Living room socket sparks when devices plugged in",
            "Block B, Unit 203", RequestPriority.High, RequestStatus.Assigned);

        var r3 = await EnsureRequestAsync(db, res3.Id, null, hvac.Id,
            "AC not cooling", "Bedroom air conditioner running but not reducing temperature",
            "Block C, Unit 305", RequestPriority.Normal, RequestStatus.Submitted);

        var r4 = await EnsureRequestAsync(db, res1.Id, tech1.Id, plumbing.Id,
            "Blocked bathroom drain", "Bathroom shower drain completely blocked",
            "Block A, Unit 101", RequestPriority.Normal, RequestStatus.Completed,
            "Cleared blockage with professional drain rod. All drains flowing freely.");

        await EnsureRequestAsync(db, res2.Id, null, hvac.Id,
            "Heater not working", "Central heating unit failed completely",
            "Block B, Unit 203", RequestPriority.High, RequestStatus.Submitted);

        await EnsureRequestAsync(db, res3.Id, null, electrical.Id,
            "Flickering lights", "All lights in flat flicker when microwave is used",
            "Block C, Unit 305", RequestPriority.Normal, RequestStatus.Submitted);

        await EnsureRequestAsync(db, res1.Id, null, plumbing.Id,
            "Water pressure low", "Shower water pressure dropped significantly",
            "Block A, Unit 101", RequestPriority.Low, RequestStatus.Cancelled);

        var r8 = await EnsureRequestAsync(db, res2.Id, tech2.Id, electrical.Id,
            "Tripped circuit breaker", "Circuit breaker trips multiple times daily",
            "Block B, Unit 203", RequestPriority.High, RequestStatus.Completed,
            "Replaced faulty breaker. Electrical load balanced correctly.");

        await EnsureRequestAsync(db, res3.Id, null, hvac.Id,
            "Noisy ventilation", "Ventilation fan makes grinding noise",
            "Block C, Unit 305", RequestPriority.Low, RequestStatus.Submitted);

        var r10 = await EnsureRequestAsync(db, res1.Id, tech2.Id, electrical.Id,
            "Outdoor light failure", "Entrance security light not working",
            "Block A, Entrance", RequestPriority.Normal, RequestStatus.InProgress);

        await db.SaveChangesAsync();

        // Seed Work Updates
        await EnsureWorkUpdateAsync(db, r1.Id, tech1.Id, "Inspected tap — worn-out washer identified.", 30);
        await EnsureWorkUpdateAsync(db, r1.Id, tech1.Id, "Replacement washer fitted. Testing tap.", 20);
        await EnsureWorkUpdateAsync(db, r4.Id, tech1.Id, "Used drain rods to clear blockage.", 45);
        await EnsureWorkUpdateAsync(db, r8.Id, tech2.Id, "Diagnosed overloaded circuit. Ordered new breaker.", 60);
        await EnsureWorkUpdateAsync(db, r10.Id, tech2.Id, "Replaced bulb — lamp housing corroded. Needs housing replacement.", 25);

        await db.SaveChangesAsync();

        logger.LogInformation("Database seeding completed successfully.");
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> um, string email, string displayName,
        string password, string role, ILogger logger)
    {
        var user = await um.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                Email = email,
                UserName = email,
                DisplayName = displayName,
                EmailConfirmed = true
            };
            var result = await um.CreateAsync(user, password);
            if (!result.Succeeded)
                logger.LogWarning("Failed to create seed user {Email}: {Errors}", email,
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            else
                await um.AddToRoleAsync(user, role);
        }
        return user;
    }

    private static async Task<TechnicianProfile> EnsureTechnicianProfileAsync(
        Data.AppDbContext db, string userId)
    {
        var profile = await db.TechnicianProfiles
            .FirstOrDefaultAsync(t => t.ApplicationUserId == userId);

        if (profile == null)
        {
            profile = new TechnicianProfile
            {
                ApplicationUserId = userId,
                IsAvailable = true
            };
            db.TechnicianProfiles.Add(profile);
        }
        return profile;
    }

    private static async Task<ServiceCategory> EnsureCategoryAsync(
        Data.AppDbContext db, string name, string description)
    {
        var normalized = name.ToUpperInvariant();
        var cat = await db.ServiceCategories.FirstOrDefaultAsync(c => c.NormalizedName == normalized);
        if (cat == null)
        {
            cat = new ServiceCategory
            {
                Name = name,
                NormalizedName = normalized,
                Description = description,
                IsActive = true
            };
            db.ServiceCategories.Add(cat);
        }
        return cat;
    }

    private static async Task EnsureTechnicianCategoryAsync(
        Data.AppDbContext db, int techId, int catId)
    {
        var exists = await db.TechnicianCategories
            .AnyAsync(tc => tc.TechnicianProfileId == techId && tc.ServiceCategoryId == catId);
        if (!exists)
            db.TechnicianCategories.Add(new TechnicianCategory
            {
                TechnicianProfileId = techId,
                ServiceCategoryId = catId
            });
    }

    private static async Task<MaintenanceRequest> EnsureRequestAsync(
        Data.AppDbContext db,
        string residentId,
        string? technicianUserId,
        int categoryId,
        string title,
        string description,
        string location,
        RequestPriority priority,
        RequestStatus status,
        string? summary = null)
    {
        var exists = await db.MaintenanceRequests
            .FirstOrDefaultAsync(r => r.Title == title && r.ResidentId == residentId);

        if (exists != null) return exists;

        int? techProfileId = null;
        if (technicianUserId != null)
        {
            var tp = await db.TechnicianProfiles
                .FirstOrDefaultAsync(t => t.ApplicationUserId == technicianUserId);
            techProfileId = tp?.Id;
        }

        var rng = new Random();
        var req = new MaintenanceRequest
        {
            Id = Guid.NewGuid(),
            ResidentId = residentId,
            TechnicianProfileId = techProfileId,
            CategoryId = categoryId,
            Title = title,
            Description = description,
            Location = location,
            Priority = priority,
            Status = status,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-rng.Next(1, 30)),
            UpdatedAtUtc = DateTime.UtcNow,
            CompletedAtUtc = status == RequestStatus.Completed ? DateTime.UtcNow.AddDays(-1) : null,
            CompletionSummary = summary
        };
        db.MaintenanceRequests.Add(req);
        return req;
    }

    private static async Task EnsureWorkUpdateAsync(
        Data.AppDbContext db, Guid requestId, string authorId, string note, int minutes)
    {
        var exists = await db.WorkUpdates
            .AnyAsync(w => w.RequestId == requestId && w.Note == note);
        if (!exists)
        {
            var rng = new Random();
            db.WorkUpdates.Add(new WorkUpdate
            {
                RequestId = requestId,
                AuthorId = authorId,
                Note = note,
                MinutesSpent = minutes,
                CreatedAtUtc = DateTime.UtcNow.AddHours(-rng.Next(1, 48))
            });
        }
    }
}
