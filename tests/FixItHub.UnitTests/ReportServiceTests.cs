using FixItHub.Domain.Entities;
using FixItHub.Domain.Enums;
using FixItHub.Infrastructure.Data;
using FixItHub.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FixItHub.UnitTests;

public class ReportServiceTests : IDisposable
{
    private readonly SqliteConnection _conn;
    private readonly AppDbContext _db;
    private readonly ReportService _reports;
    private int _queryCount;

    public ReportServiceTests()
    {
        _conn = new SqliteConnection("DataSource=:memory:");
        _conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_conn)
            .LogTo(msg =>
            {
                if (msg.Contains("Executed DbCommand")) _queryCount++;
            })
            .Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        _reports = new ReportService(_db);
    }

    [Fact]
    public async Task Reports_MatchDatabaseRecords_AndAvoidNPlusOne()
    {
        var res = new ApplicationUser { Id = "r1", UserName = "r1@t.local", Email = "r1@t.local", DisplayName = "Res" };
        var techUser = new ApplicationUser { Id = "t1", UserName = "t1@t.local", Email = "t1@t.local", DisplayName = "Tech" };
        _db.Users.AddRange(res, techUser);
        var cat = new ServiceCategory { Name = "Plumbing", NormalizedName = "PLUMBING", IsActive = true };
        _db.ServiceCategories.Add(cat);
        await _db.SaveChangesAsync();

        var tp = new TechnicianProfile { ApplicationUserId = techUser.Id, IsAvailable = true };
        _db.TechnicianProfiles.Add(tp);
        await _db.SaveChangesAsync();

        var completedReq = new MaintenanceRequest
        {
            Id = Guid.NewGuid(), ResidentId = res.Id, TechnicianProfileId = tp.Id, CategoryId = cat.Id,
            Title = "Done", Description = "Done desc", Location = "L1", Status = RequestStatus.Completed,
            CompletedAtUtc = DateTime.UtcNow
        };
        var inProgressReq = new MaintenanceRequest
        {
            Id = Guid.NewGuid(), ResidentId = res.Id, TechnicianProfileId = tp.Id, CategoryId = cat.Id,
            Title = "WIP", Description = "WIP desc", Location = "L2", Status = RequestStatus.InProgress
        };
        _db.MaintenanceRequests.AddRange(completedReq, inProgressReq);
        _db.WorkUpdates.Add(new WorkUpdate { RequestId = completedReq.Id, AuthorId = techUser.Id, Note = "Fixed", MinutesSpent = 40 });
        await _db.SaveChangesAsync();

        _queryCount = 0;
        var overview = await _reports.GetOverviewAsync();
        var catReport = (await _reports.GetCategoryReportAsync()).ToList();
        var techReport = (await _reports.GetTechnicianReportAsync()).ToList();

        Assert.Equal(2, overview.TotalRequests);
        Assert.Equal(1, overview.CompletedCount);
        Assert.Equal(1, overview.InProgressCount);
        Assert.Equal(40, overview.TotalMinutesRecorded);

        Assert.Single(catReport);
        Assert.Equal(1, catReport[0].CompletedRequests);

        Assert.Single(techReport);
        Assert.Equal(1, techReport[0].CompletedRequests);
        Assert.Equal(40, techReport[0].TotalMinutesRecorded);

        // Overview (2 queries) + Category (1 query) + Technician (1 query) = 4 queries total, no N+1
        Assert.True(_queryCount <= 5, $"Expected <= 5 SQL queries, saw {_queryCount}");
    }

    public void Dispose()
    {
        _db.Dispose();
        _conn.Dispose();
    }
}
