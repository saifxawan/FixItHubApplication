using FixItHub.Contracts.Auth;

namespace FixItHub.Application.Interfaces;

/// <summary>
/// SRP: focused on authentication workflows only.
/// ISP: auth consumers don't depend on request or category methods.
/// </summary>
public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken ct = default);
    Task LogoutAsync(string refreshToken, string userId, CancellationToken ct = default);
    Task<UserInfoResponse> GetCurrentUserAsync(string userId, CancellationToken ct = default);
}
