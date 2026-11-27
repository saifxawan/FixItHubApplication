using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace FixItHub.Presentation.Client.Services;

public class AuthStateProvider : AuthenticationStateProvider
{
    private readonly ITokenStorageService _storage;

    public AuthStateProvider(ITokenStorageService storage) => _storage = storage;

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await _storage.GetAccessTokenAsync();
        var userId = await _storage.GetUserIdAsync();
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(userId))
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

        var displayName = await _storage.GetDisplayNameAsync() ?? "User";
        var email = await _storage.GetEmailAsync() ?? string.Empty;
        var roles = await _storage.GetRolesAsync();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new(ClaimTypes.Name, displayName),
            new(ClaimTypes.Email, email)
        };
        foreach (var r in roles)
            claims.Add(new Claim(ClaimTypes.Role, r));

        return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, "jwt")));
    }

    public void NotifyAuthStateChanged() => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
}

