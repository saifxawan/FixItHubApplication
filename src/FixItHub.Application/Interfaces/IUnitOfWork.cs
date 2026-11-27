namespace FixItHub.Application.Interfaces;

/// <summary>
/// Unit of Work abstraction coordinating persistence and atomic transactions.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct = default);
}
