using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FixItHub.Contracts.Auth;

namespace FixItHub.Presentation.Client.Services;

/// <summary>
/// DelegatingHandler that:
/// 1. Attaches Bearer token (skipping public auth endpoints).
/// 2. Detects 401 Unauthorized.
/// 3. Synchronizes refresh via SemaphoreSlim to avoid concurrent token rotations.
/// 4. Clones request (including content bytes) before replay.
/// 5. Clears session if refresh fails.
/// </summary>
public class AuthHttpMessageHandler : DelegatingHandler
{
    private readonly ITokenStorageService _storage;
    private readonly AuthStateProvider _authState;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    private static readonly string[] PublicAuthPaths =
    [
        "/api/auth/login",
        "/api/auth/register",
        "/api/auth/refresh"
    ];

    public AuthHttpMessageHandler(
        ITokenStorageService storage,
        AuthStateProvider authState,
        IHttpClientFactory httpClientFactory)
    {
        _storage = storage;
        _authState = authState;
        _httpClientFactory = httpClientFactory;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri?.AbsolutePath ?? string.Empty;
        var isPublicAuth = PublicAuthPaths.Any(p => path.EndsWith(p, StringComparison.OrdinalIgnoreCase));

        if (!isPublicAuth)
        {
            var token = await _storage.GetAccessTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        // Buffer content upfront so we can safely clone and replay if 401 occurs
        byte[]? bodyBytes = null;
        string? contentType = null;
        if (request.Content != null)
        {
            bodyBytes = await request.Content.ReadAsByteArrayAsync(cancellationToken);
            contentType = request.Content.Headers.ContentType?.ToString();
        }

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized && !isPublicAuth)
        {
            var refreshed = await TryRefreshTokenAsync(cancellationToken);
            if (refreshed)
            {
                response.Dispose();
                var retryRequest = CloneRequest(request, bodyBytes, contentType);
                var newToken = await _storage.GetAccessTokenAsync();
                retryRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", newToken);
                return await base.SendAsync(retryRequest, cancellationToken);
            }
            else
            {
                await _storage.ClearAsync();
                _authState.NotifyAuthStateChanged();
            }
        }

        return response;
    }

    private async Task<bool> TryRefreshTokenAsync(CancellationToken ct)
    {
        await _refreshLock.WaitAsync(ct);
        try
        {
            var refreshToken = await _storage.GetRefreshTokenAsync();
            if (string.IsNullOrWhiteSpace(refreshToken)) return false;

            var client = _httpClientFactory.CreateClient("FixItHubAuth");
            var resp = await client.PostAsJsonAsync("api/auth/refresh", new RefreshTokenRequest(refreshToken), ct);
            if (!resp.IsSuccessStatusCode) return false;

            var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>(cancellationToken: ct);
            if (auth is null) return false;

            await _storage.SaveTokensAsync(
                auth.AccessToken,
                auth.RefreshToken,
                auth.AccessTokenExpiresAtUtc,
                auth.User.Id,
                auth.User.DisplayName,
                auth.User.Email,
                auth.User.Roles);

            _authState.NotifyAuthStateChanged();
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private static HttpRequestMessage CloneRequest(HttpRequestMessage original, byte[]? bodyBytes, string? contentType)
    {
        var clone = new HttpRequestMessage(original.Method, original.RequestUri);
        foreach (var header in original.Headers)
        {
            if (!header.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase))
                clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        if (bodyBytes != null)
        {
            clone.Content = new ByteArrayContent(bodyBytes);
            if (!string.IsNullOrWhiteSpace(contentType))
                clone.Content.Headers.TryAddWithoutValidation("Content-Type", contentType);
        }

        return clone;
    }
}
