using FixItHub.Contracts.Categories;
using FixItHub.Contracts.Requests;
using FixItHub.Domain.Entities;
using FixItHub.Domain.Enums;
using FixItHub.Infrastructure.Data;
using FixItHub.Infrastructure.Repositories;
using FixItHub.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FixItHub.UnitTests;

public class CategoryServiceTests : IDisposable
{
    private readonly SqliteConnection _conn;
    private readonly AppDbContext _db;
    private readonly CategoryService _categories;
    private readonly RequestWorkflowService _workflow;

    public CategoryServiceTests()
    {
        _conn = new SqliteConnection("DataSource=:memory:");
        _conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conn).Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        var uow = new UnitOfWork(_db);
        _categories = new CategoryService(_db, uow);
        _workflow = new RequestWorkflowService(_db, uow);
    }

    [Fact]
    public async Task CreateCategory_DuplicateCaseInsensitive_Throws()
    {
        await _categories.CreateCategoryAsync(new CreateCategoryRequest("Plumbing", "Pipes"));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _categories.CreateCategoryAsync(new CreateCategoryRequest("plumbing", "Duplicate")));
    }

    [Fact]
    public async Task DeleteCategory_ReferencedByRequest_Throws()
    {
        var user = new ApplicationUser { Id = "res-1", UserName = "res1@test.local", Email = "res1@test.local", DisplayName = "Res 1" };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var cat = await _categories.CreateCategoryAsync(new CreateCategoryRequest("Electrical", "Wiring"));
        await _workflow.CreateRequestAsync(
            new CreateRequestRequest("Broken outlet", "Outlet sparks when plugged in", "Room 101", cat.Id, RequestPriority.High),
            user.Id);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _categories.DeleteCategoryAsync(cat.Id));
    }

    [Fact]
    public async Task CreateRequest_InactiveCategory_Throws()
    {
        var user = new ApplicationUser { Id = "res-2", UserName = "res2@test.local", Email = "res2@test.local", DisplayName = "Res 2" };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var cat = await _categories.CreateCategoryAsync(new CreateCategoryRequest("HVAC", "Cooling"));
        await _categories.SetActivationAsync(cat.Id, false);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _workflow.CreateRequestAsync(
                new CreateRequestRequest("AC broken", "AC is not cooling at all", "Room 202", cat.Id, RequestPriority.Normal),
                user.Id));
    }

    public void Dispose()
    {
        _db.Dispose();
        _conn.Dispose();
    }
}
