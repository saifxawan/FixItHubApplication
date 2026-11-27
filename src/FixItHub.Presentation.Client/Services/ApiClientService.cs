using System.Net.Http.Json;
using System.Text.Json;
using FixItHub.Contracts.Auth;
using FixItHub.Contracts.Categories;
using FixItHub.Contracts.Reports;
using FixItHub.Contracts.Requests;
using FixItHub.Contracts.Sync;
using FixItHub.Contracts.Technicians;

namespace FixItHub.Presentation.Client.Services;

public class ApiClientService
{
    private readonly HttpClient _http;
    private readonly ITokenStorageService _storage;
    private readonly AuthStateProvider _authState;

    public ApiClientService(HttpClient http, ITokenStorageService storage, AuthStateProvider authState)
    {
        _http = http;
        _storage = storage;
        _authState = authState;
    }

    public string BaseAddress => _http.BaseAddress?.ToString() ?? string.Empty;

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var resp = await _http.PostAsJsonAsync("api/auth/login", request);
        await EnsureSuccessAsync(resp);
        var auth = (await resp.Content.ReadFromJsonAsync<AuthResponse>())!;
        await SaveAuthAsync(auth);
        return auth;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var resp = await _http.PostAsJsonAsync("api/auth/register", request);
        await EnsureSuccessAsync(resp);
        var auth = (await resp.Content.ReadFromJsonAsync<AuthResponse>())!;
        await SaveAuthAsync(auth);
        return auth;
    }

    public async Task LogoutAsync()
    {
        try
        {
            var refresh = await _storage.GetRefreshTokenAsync();
            if (!string.IsNullOrWhiteSpace(refresh))
                await _http.PostAsJsonAsync("api/auth/logout", new LogoutRequest(refresh));
        }
        catch { }
        finally
        {
            await _storage.ClearAsync();
            _authState.NotifyAuthStateChanged();
        }
    }

    private async Task SaveAuthAsync(AuthResponse auth)
    {
        await _storage.SaveTokensAsync(
            auth.AccessToken, auth.RefreshToken, auth.AccessTokenExpiresAtUtc,
            auth.User.Id, auth.User.DisplayName, auth.User.Email, auth.User.Roles);
        _authState.NotifyAuthStateChanged();
    }

    public async Task<List<CategoryResponse>> GetCategoriesAsync(CategoryFilterRequest? filter = null)
    {
        var qs = new List<string>();
        if (!string.IsNullOrWhiteSpace(filter?.NameSearch)) qs.Add($"NameSearch={Uri.EscapeDataString(filter.NameSearch)}");
        if (filter?.IsActive.HasValue == true) qs.Add($"IsActive={filter.IsActive.Value}");
        var url = "api/categories" + (qs.Any() ? "?" + string.Join("&", qs) : "");
        return await _http.GetFromJsonAsync<List<CategoryResponse>>(url) ?? [];
    }

    public async Task<CategoryResponse> CreateCategoryAsync(CreateCategoryRequest request)
    {
        var resp = await _http.PostAsJsonAsync("api/categories", request);
        await EnsureSuccessAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<CategoryResponse>())!;
    }

    public async Task<CategoryResponse> UpdateCategoryAsync(int id, UpdateCategoryRequest request)
    {
        var resp = await _http.PutAsJsonAsync($"api/categories/{id}", request);
        await EnsureSuccessAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<CategoryResponse>())!;
    }

    public async Task DeleteCategoryAsync(int id)
    {
        var resp = await _http.DeleteAsync($"api/categories/{id}");
        await EnsureSuccessAsync(resp);
    }

    public async Task<CategoryResponse> SetCategoryActivationAsync(int id, bool isActive)
    {
        var resp = await _http.PatchAsJsonAsync($"api/categories/{id}/activation", new SetActivationRequest(isActive));
        await EnsureSuccessAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<CategoryResponse>())!;
    }

    public async Task<List<TechnicianResponse>> GetTechniciansAsync(TechnicianFilterRequest? filter = null)
    {
        var qs = new List<string>();
        if (!string.IsNullOrWhiteSpace(filter?.NameSearch)) qs.Add($"NameSearch={Uri.EscapeDataString(filter.NameSearch)}");
        if (filter?.CategoryId.HasValue == true) qs.Add($"CategoryId={filter.CategoryId.Value}");
        if (filter?.IsAvailable.HasValue == true) qs.Add($"IsAvailable={filter.IsAvailable.Value}");
        var url = "api/technicians" + (qs.Any() ? "?" + string.Join("&", qs) : "");
        return await _http.GetFromJsonAsync<List<TechnicianResponse>>(url) ?? [];
    }

    public async Task<TechnicianResponse> UpdateTechnicianAsync(int id, UpdateTechnicianRequest request)
    {
        var resp = await _http.PutAsJsonAsync($"api/technicians/{id}", request);
        await EnsureSuccessAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<TechnicianResponse>())!;
    }

    public async Task<TechnicianResponse> UpdateTechnicianCategoriesAsync(int id, IEnumerable<int> categoryIds)
    {
        var resp = await _http.PutAsJsonAsync($"api/technicians/{id}/categories", new UpdateTechnicianCategoriesRequest(categoryIds));
        await EnsureSuccessAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<TechnicianResponse>())!;
    }

    public async Task<List<EligibleTechnicianResponse>> GetEligibleTechniciansAsync(int categoryId)
        => await _http.GetFromJsonAsync<List<EligibleTechnicianResponse>>($"api/technicians/eligible?categoryId={categoryId}") ?? [];

    public async Task<List<RequestSummaryResponse>> GetRequestsAsync(RequestFilterRequest? filter = null, CancellationToken ct = default)
    {
        var qs = new List<string>();
        if (!string.IsNullOrWhiteSpace(filter?.TitleSearch)) qs.Add($"TitleSearch={Uri.EscapeDataString(filter.TitleSearch)}");
        if (!string.IsNullOrWhiteSpace(filter?.LocationSearch)) qs.Add($"LocationSearch={Uri.EscapeDataString(filter.LocationSearch)}");
        if (filter?.Status.HasValue == true) qs.Add($"Status={filter.Status.Value}");
        if (filter?.CategoryId.HasValue == true) qs.Add($"CategoryId={filter.CategoryId.Value}");
        if (filter?.Priority.HasValue == true) qs.Add($"Priority={filter.Priority.Value}");
        qs.Add($"PageSize={filter?.PageSize ?? 50}");
        var url = "api/requests?" + string.Join("&", qs);
        return await _http.GetFromJsonAsync<List<RequestSummaryResponse>>(url, ct) ?? [];
    }

    public async Task<RequestDetailResponse?> GetRequestByIdAsync(Guid id)
        => await _http.GetFromJsonAsync<RequestDetailResponse>($"api/requests/{id}");

    public async Task<RequestDetailResponse> CreateRequestAsync(CreateRequestRequest request)
    {
        var resp = await _http.PostAsJsonAsync("api/requests", request);
        await EnsureSuccessAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<RequestDetailResponse>())!;
    }

    public async Task<RequestDetailResponse> UpdateRequestAsync(Guid id, UpdateRequestRequest request)
    {
        var resp = await _http.PutAsJsonAsync($"api/requests/{id}", request);
        await EnsureSuccessAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<RequestDetailResponse>())!;
    }

    public async Task CancelRequestAsync(Guid id)
    {
        var resp = await _http.PostAsync($"api/requests/{id}/cancel", null);
        await EnsureSuccessAsync(resp);
    }

    public async Task<RequestDetailResponse> AssignTechnicianAsync(Guid id, int technicianProfileId)
    {
        var resp = await _http.PostAsJsonAsync($"api/requests/{id}/assign", new AssignRequestRequest(technicianProfileId));
        await EnsureSuccessAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<RequestDetailResponse>())!;
    }

    public async Task<RequestDetailResponse> StartWorkAsync(Guid id)
    {
        var resp = await _http.PostAsync($"api/requests/{id}/start", null);
        await EnsureSuccessAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<RequestDetailResponse>())!;
    }

    public async Task<RequestDetailResponse> CompleteWorkAsync(Guid id, CompleteRequestRequest request)
    {
        var resp = await _http.PostAsJsonAsync($"api/requests/{id}/complete", request);
        await EnsureSuccessAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<RequestDetailResponse>())!;
    }

    public async Task<WorkUpdateResponse> AddWorkUpdateAsync(Guid id, AddWorkUpdateRequest request)
    {
        var resp = await _http.PostAsJsonAsync($"api/requests/{id}/updates", request);
        await EnsureSuccessAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<WorkUpdateResponse>())!;
    }

    public async Task<ReportOverviewResponse> GetOverviewReportAsync()
        => (await _http.GetFromJsonAsync<ReportOverviewResponse>("api/reports/overview"))!;

    public async Task<List<CategoryReportItem>> GetCategoryReportAsync()
        => await _http.GetFromJsonAsync<List<CategoryReportItem>>("api/reports/categories") ?? [];

    public async Task<List<TechnicianReportItem>> GetTechnicianReportAsync()
        => await _http.GetFromJsonAsync<List<TechnicianReportItem>>("api/reports/technicians") ?? [];

    public async Task<SyncBatchResponse> SyncOperationsAsync(SyncBatchRequest request)
    {
        var resp = await _http.PostAsJsonAsync("api/sync/operations", request);
        await EnsureSuccessAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<SyncBatchResponse>())!;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage resp)
    {
        if (resp.IsSuccessStatusCode) return;
        var body = await resp.Content.ReadAsStringAsync();
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var err))
                throw new InvalidOperationException(err.GetString() ?? resp.ReasonPhrase);
        }
        catch (JsonException) { }
        throw new HttpRequestException($"Request failed ({(int)resp.StatusCode} {resp.ReasonPhrase}): {body}");
    }
}

