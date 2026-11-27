using FixItHub.Contracts.Requests;
using FixItHub.Domain.Entities;
using FixItHub.Domain.Enums;
using FixItHub.Infrastructure.Data;
using FixItHub.Infrastructure.Repositories;
using FixItHub.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FixItHub.UnitTests;

public class RequestWorkflowTests : IDisposable
{
    private readonly SqliteConnection _conn;
    private readonly AppDbContext _db;
    private readonly RequestWorkflowService _workflow;
    private readonly WorkUpdateService _workUpdates;

    public RequestWorkflowTests()
    {
        _conn = new SqliteConnection("DataSource=:memory:");
        _conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conn).Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        var uow = new UnitOfWork(_db);
        _workflow = new RequestWorkflowService(_db, uow);
        _workUpdates = new WorkUpdateService(_db, uow);
    }

    private async Task<(ApplicationUser resident, TechnicianProfile eligibleTech, TechnicianProfile unavailTech, TechnicianProfile unskilledTech, ServiceCategory cat)> SeedScenarioAsync()
    {
        var resident = new ApplicationUser { Id = "res-1", UserName = "r@test.local", Email = "r@test.local", DisplayName = "Resident" };
        var u1 = new ApplicationUser { Id = "tech-1", UserName = "t1@test.local", Email = "t1@test.local", DisplayName = "Tech Eligible" };
        var u2 = new ApplicationUser { Id = "tech-2", UserName = "t2@test.local", Email = "t2@test.local", DisplayName = "Tech Unavailable" };
        var u3 = new ApplicationUser { Id = "tech-3", UserName = "t3@test.local", Email = "t3@test.local", DisplayName = "Tech Unskilled" };
        _db.Users.AddRange(resident, u1, u2, u3);

        var cat = new ServiceCategory { Name = "Plumbing", NormalizedName = "PLUMBING", Description = "Pipes", IsActive = true };
        var otherCat = new ServiceCategory { Name = "Electrical", NormalizedName = "ELECTRICAL", Description = "Wiring", IsActive = true };
        _db.ServiceCategories.AddRange(cat, otherCat);
        await _db.SaveChangesAsync();

        var tp1 = new TechnicianProfile { ApplicationUserId = u1.Id, IsAvailable = true };
        var tp2 = new TechnicianProfile { ApplicationUserId = u2.Id, IsAvailable = false };
        var tp3 = new TechnicianProfile { ApplicationUserId = u3.Id, IsAvailable = true };
        _db.TechnicianProfiles.AddRange(tp1, tp2, tp3);
        await _db.SaveChangesAsync();

        _db.TechnicianCategories.AddRange(
            new TechnicianCategory { TechnicianProfileId = tp1.Id, ServiceCategoryId = cat.Id },
            new TechnicianCategory { TechnicianProfileId = tp2.Id, ServiceCategoryId = cat.Id },
            new TechnicianCategory { TechnicianProfileId = tp3.Id, ServiceCategoryId = otherCat.Id }
        );
        await _db.SaveChangesAsync();

        return (resident, tp1, tp2, tp3, cat);
    }

    [Fact]
    public async Task Assignment_ValidatesAvailabilityAndSkill()
    {
        var (res, eligible, unavail, unskilled, cat) = await SeedScenarioAsync();
        var req = await _workflow.CreateRequestAsync(
            new CreateRequestRequest("Leak", "Pipe leaking under sink", "Unit 1", cat.Id, RequestPriority.High),
            res.Id);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _workflow.AssignTechnicianAsync(req.Id, unavail.Id, "coord-1"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _workflow.AssignTechnicianAsync(req.Id, unskilled.Id, "coord-1"));

        var assigned = await _workflow.AssignTechnicianAsync(req.Id, eligible.Id, "coord-1");
        Assert.Equal(RequestStatus.Assigned, assigned.Status);
        Assert.Equal(eligible.Id, assigned.TechnicianProfileId);
    }

    [Fact]
    public async Task CompleteWork_RequiresPriorWorkUpdate_AndIsAtomic()
    {
        var (res, eligible, _, _, cat) = await SeedScenarioAsync();
        var req = await _workflow.CreateRequestAsync(
            new CreateRequestRequest("Pipe Burst", "Main kitchen pipe burst", "Unit 2", cat.Id, RequestPriority.High),
            res.Id);

        await _workflow.AssignTechnicianAsync(req.Id, eligible.Id, "coord-1");
        await _workflow.StartWorkAsync(req.Id, eligible.ApplicationUserId);

        // Fails without prior work update and rolls back cleanly (remains InProgress)
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _workflow.CompleteWorkAsync(req.Id, new CompleteRequestRequest("Done", "Final", 10), eligible.ApplicationUserId));

        var stillInProgress = await _db.MaintenanceRequests.AsNoTracking().FirstAsync(r => r.Id == req.Id);
        Assert.Equal(RequestStatus.InProgress, stillInProgress.Status);
        Assert.Null(stillInProgress.CompletedAtUtc);

        // Add work update, then complete
        await _workUpdates.AddUpdateAsync(req.Id, new AddWorkUpdateRequest("Replaced pipe joint", 30), eligible.ApplicationUserId);
        var completed = await _workflow.CompleteWorkAsync(
            req.Id,
            new CompleteRequestRequest("Pipe fixed and pressure tested.", "Final inspection", 15),
            eligible.ApplicationUserId);

        Assert.Equal(RequestStatus.Completed, completed.Status);
        Assert.NotNull(completed.CompletedAtUtc);
        Assert.Equal(2, completed.WorkUpdates.Count());
    }

    [Fact]
    public async Task InvalidTransitions_ThrowInvalidOperation()
    {
        var (res, eligible, _, _, cat) = await SeedScenarioAsync();
        var req = await _workflow.CreateRequestAsync(
            new CreateRequestRequest("Tap Drip", "Tap drips slowly", "Unit 3", cat.Id, RequestPriority.Low),
            res.Id);

        // Cannot start work when not assigned
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _workflow.StartWorkAsync(req.Id, eligible.ApplicationUserId));

        // Cancel Submitted request -> terminal
        await _workflow.CancelRequestAsync(req.Id, res.Id);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _workflow.AssignTechnicianAsync(req.Id, eligible.Id, "coord-1"));
    }

    public void Dispose()
    {
        _db.Dispose();
        _conn.Dispose();
    }
}
