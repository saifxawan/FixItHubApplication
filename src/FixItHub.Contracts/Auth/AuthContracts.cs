using System.ComponentModel.DataAnnotations;

namespace FixItHub.Contracts.Auth;

public record RegisterRequest(
    [Required, StringLength(100, MinimumLength = 2)] string DisplayName,
    [Required, EmailAddress] string Email,
    [Phone] string? PhoneNumber,
    [Required, MinLength(6)] string Password,
    [Required] string ConfirmPassword
);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record RefreshTokenRequest(
    [Required] string RefreshToken
);

public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAtUtc,
    UserInfoResponse User
);

public record UserInfoResponse(
    string Id,
    string DisplayName,
    string Email,
    string? PhoneNumber,
    IEnumerable<string> Roles
);

public record LogoutRequest(
    [Required] string RefreshToken
);
