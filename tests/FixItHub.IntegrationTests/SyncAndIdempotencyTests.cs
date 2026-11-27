using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FixItHub.Contracts.Auth;
using FixItHub.Contracts.Categories;
using FixItHub.Contracts.Requests;
using FixItHub.Contracts.Sync;
using FixItHub.Domain.Enums;

namespace FixItHub.IntegrationTests;

public class SyncAndIdempotencyTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public SyncAndIdempotencyTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task SyncOperation_DuplicateOperationId_IsIdempotent()
    {
        var login = await (await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("alice@fixithub.local", "Resident@1234!"))).Content.ReadFromJsonAsync<AuthResponse>();

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        var cats = await _client.GetFromJsonAsync<List<CategoryResponse>>("/api/categories");
        var opId = Guid.NewGuid();
        var payload = JsonSerializer.Serialize(new CreateRequestRequest(
            "Offline Sync Test", "Offline draft synced once", "Unit 99", cats!.First().Id, RequestPriority.Normal));

        var batch = new SyncBatchRequest([new SyncOperationRequest(opId, OperationType.CreateRequest, payload)]);

        var firstResp = await (await _client.PostAsJsonAsync("/api/sync/operations", batch)).Content.ReadFromJsonAsync<SyncBatchResponse>();
        Assert.NotNull(firstResp);
        Assert.False(firstResp.Results.Single().IsIdempotentReplay);

        // Replay exact same OperationId -> must return IsIdempotentReplay = true without duplicate creation
        var secondResp = await (await _client.PostAsJsonAsync("/api/sync/operations", batch)).Content.ReadFromJsonAsync<SyncBatchResponse>();
        Assert.NotNull(secondResp);
        Assert.True(secondResp.Results.Single().IsIdempotentReplay);
        Assert.Equal(firstResp.Results.Single().ResultPayload, secondResp.Results.Single().ResultPayload);

        _client.DefaultRequestHeaders.Authorization = null;
    }

    [Fact]
    public async Task SyncOperation_StaleTechnicianNoteOnCompletedRequest_ReturnsConflict()
    {
        var techLogin = await (await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("john.plumber@fixithub.local", "Tech@1234!"))).Content.ReadFromJsonAsync<AuthResponse>();

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", techLogin!.AccessToken);
        var requests = await _client.GetFromJsonAsync<List<RequestSummaryResponse>>("/api/requests");
        var completedReq = requests!.First(r => r.Status == RequestStatus.Completed);

        var opId = Guid.NewGuid();
        var payload = JsonSerializer.Serialize(new { RequestId = completedReq.Id, Note = "Stale offline note", MinutesSpent = 10 });
        var batch = new SyncBatchRequest([new SyncOperationRequest(opId, OperationType.AddWorkUpdate, payload)]);

        var resp = await _client.PostAsJsonAsync("/api/sync/operations", batch);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var result = await resp.Content.ReadFromJsonAsync<SyncBatchResponse>();
        Assert.Contains("\"conflict\":true", result!.Results.Single().ResultPayload);

        _client.DefaultRequestHeaders.Authorization = null;
    }
}
