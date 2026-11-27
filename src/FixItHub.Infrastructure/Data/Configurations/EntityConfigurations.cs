using FixItHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixItHub.Infrastructure.Data.Configurations;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(u => u.DisplayName)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(u => u.CreatedAtUtc).IsRequired();
        builder.Property(u => u.UpdatedAtUtc).IsRequired();
    }
}

public class TechnicianProfileConfiguration : IEntityTypeConfiguration<TechnicianProfile>
{
    public void Configure(EntityTypeBuilder<TechnicianProfile> builder)
    {
        builder.HasKey(t => t.Id);

        builder.HasOne(t => t.User)
               .WithOne(u => u.TechnicianProfile)
               .HasForeignKey<TechnicianProfile>(t => t.ApplicationUserId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.Property(t => t.ApplicationUserId).IsRequired();
        builder.HasIndex(t => t.ApplicationUserId).IsUnique();
    }
}

public class ServiceCategoryConfiguration : IEntityTypeConfiguration<ServiceCategory>
{
    public void Configure(EntityTypeBuilder<ServiceCategory> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).IsRequired().HasMaxLength(100);
        builder.Property(c => c.NormalizedName).IsRequired().HasMaxLength(100);
        builder.Property(c => c.Description).HasMaxLength(500);

        // Case-insensitive uniqueness via normalized name index
        builder.HasIndex(c => c.NormalizedName).IsUnique();
    }
}

public class TechnicianCategoryConfiguration : IEntityTypeConfiguration<TechnicianCategory>
{
    public void Configure(EntityTypeBuilder<TechnicianCategory> builder)
    {
        // Composite primary key (enforces uniqueness)
        builder.HasKey(tc => new { tc.TechnicianProfileId, tc.ServiceCategoryId });

        builder.HasOne(tc => tc.TechnicianProfile)
               .WithMany(t => t.TechnicianCategories)
               .HasForeignKey(tc => tc.TechnicianProfileId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(tc => tc.ServiceCategory)
               .WithMany(c => c.TechnicianCategories)
               .HasForeignKey(tc => tc.ServiceCategoryId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}

public class MaintenanceRequestConfiguration : IEntityTypeConfiguration<MaintenanceRequest>
{
    public void Configure(EntityTypeBuilder<MaintenanceRequest> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever(); // Client sets GUID

        builder.Property(r => r.Title).IsRequired().HasMaxLength(200);
        builder.Property(r => r.Description).IsRequired().HasMaxLength(2000);
        builder.Property(r => r.Location).IsRequired().HasMaxLength(300);
        builder.Property(r => r.CompletionSummary).HasMaxLength(2000);

        builder.Property(r => r.Priority).IsRequired();
        builder.Property(r => r.Status).IsRequired();

        // Resident → Requests (one-to-many, restrict to preserve history)
        builder.HasOne(r => r.Resident)
               .WithMany(u => u.ResidentRequests)
               .HasForeignKey(r => r.ResidentId)
               .OnDelete(DeleteBehavior.Restrict);

        // Technician → Assigned Requests (nullable FK, restrict delete)
        builder.HasOne(r => r.AssignedTechnician)
               .WithMany(t => t.AssignedRequests)
               .HasForeignKey(r => r.TechnicianProfileId)
               .OnDelete(DeleteBehavior.SetNull)
               .IsRequired(false);

        // Category → Requests
        builder.HasOne(r => r.Category)
               .WithMany(c => c.Requests)
               .HasForeignKey(r => r.CategoryId)
               .OnDelete(DeleteBehavior.Restrict);

        // Indexes for filtering
        builder.HasIndex(r => r.ResidentId);
        builder.HasIndex(r => r.Status);
        builder.HasIndex(r => r.CategoryId);
        builder.HasIndex(r => r.TechnicianProfileId);
        builder.HasIndex(r => r.CreatedAtUtc);
    }
}

public class WorkUpdateConfiguration : IEntityTypeConfiguration<WorkUpdate>
{
    public void Configure(EntityTypeBuilder<WorkUpdate> builder)
    {
        builder.HasKey(w => w.Id);

        builder.Property(w => w.Note).IsRequired().HasMaxLength(2000);
        builder.Property(w => w.MinutesSpent).IsRequired();

        builder.HasOne(w => w.Request)
               .WithMany(r => r.WorkUpdates)
               .HasForeignKey(w => w.RequestId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(w => w.Author)
               .WithMany(u => u.WorkUpdates)
               .HasForeignKey(w => w.AuthorId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(w => w.RequestId);
        builder.HasIndex(w => w.CreatedAtUtc);
    }
}

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TokenHash).IsRequired().HasMaxLength(256);
        builder.Property(t => t.UserId).IsRequired();

        builder.HasOne(t => t.User)
               .WithMany(u => u.RefreshTokens)
               .HasForeignKey(t => t.UserId)
               .OnDelete(DeleteBehavior.Cascade);

        // Self-reference for rotation chain
        builder.HasOne(t => t.ReplacementToken)
               .WithMany()
               .HasForeignKey(t => t.ReplacementTokenId)
               .OnDelete(DeleteBehavior.Restrict)
               .IsRequired(false);

        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasIndex(t => t.UserId);
    }
}

public class ProcessedOperationConfiguration : IEntityTypeConfiguration<ProcessedOperation>
{
    public void Configure(EntityTypeBuilder<ProcessedOperation> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.OperationId).IsRequired();
        builder.Property(p => p.OwnerUserId).IsRequired().HasMaxLength(450);
        builder.Property(p => p.OperationType).IsRequired().HasMaxLength(100);
        builder.Property(p => p.ResultPayload).IsRequired();

        // Unique index on OperationId — enforces idempotency at database level
        builder.HasIndex(p => p.OperationId).IsUnique();
        builder.HasIndex(p => p.OwnerUserId);
    }
}
