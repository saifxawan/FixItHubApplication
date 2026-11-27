using FixItHub.Application.Interfaces;
using FixItHub.Infrastructure.Data;

namespace FixItHub.Infrastructure.Repositories;

/// <summary>
/// Unit of Work implementation.
/// SRP: Coordinates database commits — does not contain business logic.
/// DIP: Application depends on IUnitOfWork, not this concrete class.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    public UnitOfWork(AppDbContext db)
    {
        _db = db;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);

    public async Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            await action();
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }
}
