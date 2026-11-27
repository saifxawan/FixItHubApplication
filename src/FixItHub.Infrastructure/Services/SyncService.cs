using System.Text.Json;
using FixItHub.Application.Interfaces;
using FixItHub.Contracts.Requests;
using FixItHub.Contracts.Sync;
using FixItHub.Domain.Entities;
using FixItHub.Domain.Enums;
using FixItHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FixItHub.Infrastructure.Services;

/// <summary>
/// SRP: Handles offline sync operation replay.
/// Idempotent: same OperationId never creates duplicate data; operation + ProcessedOperation are committed atomically.
/// </summary>
public class SyncService : ISyncService
{
    private readonly AppDbContext _db;
    private readonly IUnitOfWork _uow;
    private readonly IRequestWorkflow _workflow;
    private readonly IWorkUpdateService _workUpdateService;

    public SyncService(AppDbContext db, IUnitOfWork uow, IRequestWorkflow workflow, IWorkUpdateService workUpdateService)
    {
        _db = db;
        _uow = uow;
        _workflow = workflow;
        _workUpdateService = workUpdateService;
    }

    public async Task<SyncBatchResponse> ProcessOperationsAsync(
        SyncBatchRequest request, string userId, CancellationToken ct = default)
    {
        var results = new List<SyncOperationResponse>();
        foreach (var op in request.Operations)
            results.Add(await ProcessSingleOperationAsync(op, userId, ct));
        return new SyncBatchResponse(results);
    }

    private async Task<SyncOperationResponse> ProcessSingleOperationAsync(
        SyncOperationRequest op, string userId, CancellationToken ct)
    {
        var existing = await _db.ProcessedOperations
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.OperationId == op.OperationId, ct);

        if (existing != null)
            return new SyncOperationResponse(op.OperationId, true, existing.ResultPayload);

        try
        {
            string resultPayload = string.Empty;

            await _uow.ExecuteInTransactionAsync(async () =>
            {
                switch (op.OperationType)
                {
                    case OperationType.CreateRequest:
                        var createReq = JsonSerializer.Deserialize<CreateRequestRequest>(op.Payload)
                            ?? throw new InvalidOperationException("Invalid CreateRequest payload.");
                        var created = await _workflow.CreateRequestAsync(createReq, userId, ct);
                        resultPayload = JsonSerializer.Serialize(created);
                        break;

                    case OperationType.AddWorkUpdate:
                        var updatePayload = JsonSerializer.Deserialize<AddWorkUpdateSyncPayload>(op.Payload)
                            ?? throw new InvalidOperationException("Invalid AddWorkUpdate payload.");

                        var reqCheck = await _db.MaintenanceRequests
                            .Include(r => r.AssignedTechnician)
                            .FirstOrDefaultAsync(r => r.Id == updatePayload.RequestId, ct);

                        if (reqCheck == null)
                            throw new InvalidOperationException("Request not found.");
                        if (reqCheck.Status != RequestStatus.InProgress)
                            throw new ConflictException("Request is no longer InProgress. Stale note conflict.");
                        if (reqCheck.AssignedTechnician?.ApplicationUserId != userId)
                            throw new ConflictException("You are no longer the assigned technician. Stale note conflict.");

                        var addReq = new AddWorkUpdateRequest(updatePayload.Note, updatePayload.MinutesSpent);
                        var update = await _workUpdateService.AddUpdateAsync(updatePayload.RequestId, addReq, userId, ct);
                        resultPayload = JsonSerializer.Serialize(update);
                        break;

                    default:
                        throw new InvalidOperationException($"Unknown operation type: {op.OperationType}");
                }

                _db.ProcessedOperations.Add(new ProcessedOperation
                {
                    OperationId = op.OperationId,
                    OwnerUserId = userId,
                    OperationType = op.OperationType.ToString(),
                    ResultPayload = resultPayload,
                    ProcessedAtUtc = DateTime.UtcNow
                });
            }, ct);

            return new SyncOperationResponse(op.OperationId, false, resultPayload);
        }
        catch (DbUpdateException)
        {
            // Handle concurrent duplicate submission race condition
            var raced = await _db.ProcessedOperations
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.OperationId == op.OperationId, ct);
            if (raced != null)
                return new SyncOperationResponse(op.OperationId, true, raced.ResultPayload);

            return new SyncOperationResponse(op.OperationId, false, JsonSerializer.Serialize(new { error = "Database conflict during sync." }));
        }
        catch (ConflictException ex)
        {
            return new SyncOperationResponse(op.OperationId, false, JsonSerializer.Serialize(new { error = ex.Message, conflict = true }));
        }
        catch (Exception ex)
        {
            return new SyncOperationResponse(op.OperationId, false, JsonSerializer.Serialize(new { error = ex.Message }));
        }
    }
}

public record AddWorkUpdateSyncPayload(Guid RequestId, string Note, int MinutesSpent);

public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
