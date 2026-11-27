using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FixItHub.Contracts.Auth;
using FixItHub.Contracts.Requests;
using FixItHub.Domain.Enums;

namespace FixItHub.IntegrationTests;

public class AuthAndAuthorizationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthAndAuthorizationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ProtectedEndpoint_Unauthenticated_Returns401()
    {
        var resp = await _client.GetAsync("/api/requests");
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Register_CreatesResidentOnly_AndLoginSucceeds()
    {
        var email = $"newres_{Guid.NewGuid():N}@test.local";
        var regResp = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("New Resident", email, null, "Pass@1234!", "Pass@1234!"));

        Assert.Equal(HttpStatusCode.OK, regResp.StatusCode);
        var auth = await regResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.Contains("Resident", auth.User.Roles);
        Assert.DoesNotContain("Coordinator", auth.User.Roles);
    }

    [Fact]
    public async Task RefreshTokenRotation_AndRevokeReuseFails_AndLogoutRevokes()
    {
        var loginResp = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("alice@fixithub.local", "Resident@1234!"));
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var auth1 = (await loginResp.Content.ReadFromJsonAsync<AuthResponse>())!;

        // Refresh once -> succeeds and rotates
        var refreshResp = await _client.PostAsJsonAsync("/api/auth/refresh",
            new RefreshTokenRequest(auth1.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, refreshResp.StatusCode);
        var auth2 = (await refreshResp.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.NotEqual(auth1.RefreshToken, auth2.RefreshToken);

        // Reusing rotated (revoked) token -> fails with 401
        var reuseResp = await _client.PostAsJsonAsync("/api/auth/refresh",
            new RefreshTokenRequest(auth1.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResp.StatusCode);

        // Logout revokes auth2 refresh token
        var authedClient = _client;
        authedClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth2.AccessToken);
        var logoutResp = await authedClient.PostAsJsonAsync("/api/auth/logout", new LogoutRequest(auth2.RefreshToken));
        Assert.Equal(HttpStatusCode.NoContent, logoutResp.StatusCode);

        var afterLogoutRefresh = await _client.PostAsJsonAsync("/api/auth/refresh",
            new RefreshTokenRequest(auth2.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogoutRefresh.StatusCode);
        _client.DefaultRequestHeaders.Authorization = null;
    }

    [Fact]
    public async Task Resident_CannotAccessAnotherResidentsRequest_Returns403()
    {
        // Login as Alice and create a request
        var aliceLogin = await (await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("alice@fixithub.local", "Resident@1234!"))).Content.ReadFromJsonAsync<AuthResponse>();

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", aliceLogin!.AccessToken);
        var cats = await _client.GetFromJsonAsync<List<FixItHub.Contracts.Categories.CategoryResponse>>("/api/categories");
        var createResp = await _client.PostAsJsonAsync("/api/requests",
            new CreateRequestRequest("Alice Private", "Sink leak in kitchen", "Unit A1", cats!.First().Id, RequestPriority.Normal));
        var created = (await createResp.Content.ReadFromJsonAsync<RequestDetailResponse>())!;

        // Login as Bob and try to read Alice's request
        var bobLogin = await (await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("bob@fixithub.local", "Resident@1234!"))).Content.ReadFromJsonAsync<AuthResponse>();

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bobLogin!.AccessToken);
        var forbiddenResp = await _client.GetAsync($"/api/requests/{created.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResp.StatusCode);

        // Bob also cannot access Coordinator-only endpoints
        var coordForbidden = await _client.GetAsync("/api/reports/overview");
        Assert.Equal(HttpStatusCode.Forbidden, coordForbidden.StatusCode);
        _client.DefaultRequestHeaders.Authorization = null;
    }
}
