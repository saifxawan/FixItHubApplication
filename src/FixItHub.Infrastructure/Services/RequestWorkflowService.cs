using FixItHub.Application.Interfaces;
using FixItHub.Contracts.Requests;
using FixItHub.Domain.Entities;
using FixItHub.Domain.Enums;
using FixItHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FixItHub.Infrastructure.Services;

/// <summary>
/// SRP: Handles request lifecycle state transitions only.
/// DIP: Registered as IRequestWorkflow.
/// LSP: Returns RequestDetailResponse consistently, same contract as IRequestReader.
/// </summary>
public class RequestWorkflowService : IRequestWorkflow
{
    private readonly AppDbContext _db;
    private readonly IUnitOfWork _uow;

    public RequestWorkflowService(AppDbContext db, IUnitOfWork uow)
    {
        _db = db;
        _uow = uow;
    }

    public async Task<RequestDetailResponse> CreateRequestAsync(
        CreateRequestRequest request, string residentId, CancellationToken ct = default)
    {
        var category = await _db.ServiceCategories.FindAsync([request.CategoryId], ct)
            ?? throw new KeyNotFoundException("Category not found.");

        if (!category.IsActive)
            throw new InvalidOperationException("Cannot create a request for an inactive category.");

        var entity = new MaintenanceRequest
        {
            Id = Guid.NewGuid(),
            ResidentId = residentId,
            CategoryId = request.CategoryId,
            Title = request.Title,
            Description = request.Description,
            Location = request.Location,
            Priority = request.Priority,
            Status = RequestStatus.Submitted,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        _db.MaintenanceRequests.Add(entity);
        await _uow.SaveChangesAsync(ct);

        return await LoadDetailAsync(entity.Id, ct)
            ?? throw new InvalidOperationException("Failed to load newly created request.");
    }

    public async Task<RequestDetailResponse> UpdateRequestAsync(
        Guid id, UpdateRequestRequest request, string residentId, CancellationToken ct = default)
    {
        var entity = await _db.MaintenanceRequests.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Request not found.");

        if (entity.ResidentId != residentId)
            throw new UnauthorizedAccessException("You do not own this request.");

        if (entity.Status != RequestStatus.Submitted)
            throw new InvalidOperationException("Request can only be edited while in Submitted status.");

        entity.Title = request.Title;
        entity.Description = request.Description;
        entity.Location = request.Location;
        entity.Priority = request.Priority;
        entity.UpdatedAtUtc = DateTime.UtcNow;

        await _uow.SaveChangesAsync(ct);
        return await LoadDetailAsync(id, ct) ?? throw new InvalidOperationException("Failed to reload request.");
    }

    public async Task CancelRequestAsync(Guid id, string residentId, CancellationToken ct = default)
    {
        var entity = await _db.MaintenanceRequests.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Request not found.");

        if (entity.ResidentId != residentId)
            throw new UnauthorizedAccessException("You do not own this request.");

        if (entity.Status != RequestStatus.Submitted)
            throw new InvalidOperationException("Only Submitted requests can be cancelled.");

        entity.Status = RequestStatus.Cancelled;
        entity.UpdatedAtUtc = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<RequestDetailResponse> AssignTechnicianAsync(
        Guid id, int technicianProfileId, string coordinatorId, CancellationToken ct = default)
    {
        var entity = await _db.MaintenanceRequests.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Request not found.");

        if (entity.Status != RequestStatus.Submitted && entity.Status != RequestStatus.Assigned)
            throw new InvalidOperationException("Request must be Submitted or Assigned to reassign.");

        var tech = await _db.TechnicianProfiles
            .Include(t => t.TechnicianCategories)
            .SingleOrDefaultAsync(t => t.Id == technicianProfileId, ct)
            ?? throw new KeyNotFoundException("Technician not found.");

        if (!tech.IsAvailable)
            throw new InvalidOperationException("Technician is not currently available.");

        var hasSkill = tech.TechnicianCategories.Any(tc => tc.ServiceCategoryId == entity.CategoryId);
        if (!hasSkill)
            throw new InvalidOperationException("Technician does not have the required category skill.");

        entity.TechnicianProfileId = technicianProfileId;
        entity.Status = RequestStatus.Assigned;
        entity.UpdatedAtUtc = DateTime.UtcNow;

        await _uow.SaveChangesAsync(ct);
        return await LoadDetailAsync(id, ct) ?? throw new InvalidOperationException("Failed to reload request.");
    }

    public async Task<RequestDetailResponse> StartWorkAsync(
        Guid id, string technicianUserId, CancellationToken ct = default)
    {
        var entity = await _db.MaintenanceRequests
            .Include(r => r.AssignedTechnician)
            .SingleOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new KeyNotFoundException("Request not found.");

        if (entity.AssignedTechnician?.ApplicationUserId != technicianUserId)
            throw new UnauthorizedAccessException("You are not the assigned technician for this request.");

        if (entity.Status != RequestStatus.Assigned)
            throw new InvalidOperationException("Request must be Assigned to start work.");

        entity.Status = RequestStatus.InProgress;
        entity.UpdatedAtUtc = DateTime.UtcNow;

        await _uow.SaveChangesAsync(ct);
        return await LoadDetailAsync(id, ct) ?? throw new InvalidOperationException("Failed to reload request.");
    }

    public async Task<RequestDetailResponse> CompleteWorkAsync(
        Guid id, CompleteRequestRequest request, string technicianUserId, CancellationToken ct = default)
    {
        // All changes in one atomic transaction
        await _uow.ExecuteInTransactionAsync(async () =>
        {
            var entity = await _db.MaintenanceRequests
                .Include(r => r.AssignedTechnician)
                .Include(r => r.WorkUpdates)
                .SingleOrDefaultAsync(r => r.Id == id, ct)
                ?? throw new KeyNotFoundException("Request not found.");

            if (entity.AssignedTechnician?.ApplicationUserId != technicianUserId)
                throw new UnauthorizedAccessException("You are not the assigned technician for this request.");

            if (entity.Status != RequestStatus.InProgress)
                throw new InvalidOperationException("Request must be InProgress to complete.");

            if (!entity.WorkUpdates.Any())
                throw new InvalidOperationException("At least one work update must be posted before completing.");

            if (string.IsNullOrWhiteSpace(request.CompletionSummary))
                throw new InvalidOperationException("Completion summary is required.");

            // Add final work update
            var finalUpdate = new WorkUpdate
            {
                RequestId = id,
                AuthorId = technicianUserId,
                Note = request.FinalNote,
                MinutesSpent = request.MinutesSpent,
                CreatedAtUtc = DateTime.UtcNow
            };
            _db.WorkUpdates.Add(finalUpdate);

            entity.CompletionSummary = request.CompletionSummary;
            entity.Status = RequestStatus.Completed;
            entity.CompletedAtUtc = DateTime.UtcNow;
            entity.UpdatedAtUtc = DateTime.UtcNow;
            // SaveChanges happens inside ExecuteInTransactionAsync
        }, ct);

        return await LoadDetailAsync(id, ct) ?? throw new InvalidOperationException("Failed to reload request.");
    }

    private async Task<RequestDetailResponse?> LoadDetailAsync(Guid id, CancellationToken ct)
    {
        return await _db.MaintenanceRequests
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RequestDetailResponse(
                r.Id,
                r.Title,
                r.Description,
                r.Location,
                r.CategoryId,
                r.Category.Name,
                r.ResidentId,
                r.Resident.DisplayName,
                r.TechnicianProfileId,
                r.AssignedTechnician != null ? r.AssignedTechnician.User.DisplayName : null,
                r.Priority,
                r.Status,
                r.CreatedAtUtc,
                r.UpdatedAtUtc,
                r.CompletedAtUtc,
                r.CompletionSummary,
                r.WorkUpdates.OrderBy(w => w.CreatedAtUtc).Select(w => new WorkUpdateResponse(
                    w.Id, w.RequestId, w.Author.DisplayName, w.Note, w.MinutesSpent, w.CreatedAtUtc))
            ))
            .FirstOrDefaultAsync(ct);
    }
}
