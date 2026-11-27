using FixItHub.Presentation.Client.Models;
using Microsoft.EntityFrameworkCore;

namespace FixItHub.Presentation.Client.Data;

/// <summary>Client-side SQLite DbContext for offline cache and durable sync queue.</summary>
public class LocalDbContext : DbContext
{
    public LocalDbContext(DbContextOptions<LocalDbContext> options) : base(options) { }

    public DbSet<CachedRequestSummary> CachedRequestSummaries => Set<CachedRequestSummary>();
    public DbSet<CachedRequestDetail> CachedRequestDetails => Set<CachedRequestDetail>();
    public DbSet<CachedCategory> CachedCategories => Set<CachedCategory>();
    public DbSet<SyncQueueItem> SyncQueueItems => Set<SyncQueueItem>();
    public DbSet<LocalSyncMetadata> LocalSyncMetadata => Set<LocalSyncMetadata>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CachedRequestSummary>().HasIndex(x => x.OwnerUserId);
        modelBuilder.Entity<CachedRequestDetail>().HasIndex(x => x.OwnerUserId);
        modelBuilder.Entity<SyncQueueItem>().HasIndex(x => new { x.OwnerUserId, x.SyncStatus });
    }
}

