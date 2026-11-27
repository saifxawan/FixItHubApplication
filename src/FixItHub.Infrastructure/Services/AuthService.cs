using System.Security.Cryptography;
using System.Text;
using FixItHub.Application.Interfaces;
using FixItHub.Contracts.Auth;
using FixItHub.Domain.Entities;
using FixItHub.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace FixItHub.Infrastructure.Services;

/// <summary>
/// SRP: Handles all authentication workflows — registration, login, token refresh, logout.
/// DIP: Registered as IAuthService; consumers never depend on this concrete class.
/// </summary>
public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        IConfiguration config)
    {
        _userManager = userManager;
        _db = db;
        _config = config;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (request.Password != request.ConfirmPassword)
            throw new InvalidOperationException("Passwords do not match.");

        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing != null)
            throw new InvalidOperationException("An account with this email already exists.");

        var user = new ApplicationUser
        {
            DisplayName = request.DisplayName,
            Email = request.Email,
            UserName = request.Email,
            PhoneNumber = request.PhoneNumber,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));

        // Public registration assigns only the Resident role — never coordinator or technician
        await _userManager.AddToRoleAsync(user, "Resident");

        return await BuildAuthResponseAsync(user, ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email)
            ?? throw new UnauthorizedAccessException("Invalid credentials.");

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
            throw new UnauthorizedAccessException("Invalid credentials.");

        return await BuildAuthResponseAsync(user, ct);
    }

    public async Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        var hash = HashToken(refreshToken);
        var stored = await _db.RefreshTokens
            .Include(t => t.User)
            .SingleOrDefaultAsync(t => t.TokenHash == hash, ct)
            ?? throw new UnauthorizedAccessException("Invalid refresh token.");

        if (!stored.IsActive)
            throw new UnauthorizedAccessException("Refresh token has expired or been revoked.");

        // Rotate: revoke current token
        stored.RevokedAtUtc = DateTime.UtcNow;

        return await BuildAuthResponseAsync(stored.User, ct, stored);
    }

    public async Task LogoutAsync(string refreshToken, string userId, CancellationToken ct = default)
    {
        var hash = HashToken(refreshToken);
        var stored = await _db.RefreshTokens
            .SingleOrDefaultAsync(t => t.TokenHash == hash && t.UserId == userId, ct);

        if (stored != null && stored.IsActive)
        {
            stored.RevokedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task<UserInfoResponse> GetCurrentUserAsync(string userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");
        var roles = await _userManager.GetRolesAsync(user);
        return MapToUserInfo(user, roles);
    }

    // ---- Private helpers ----

    private async Task<AuthResponse> BuildAuthResponseAsync(
        ApplicationUser user,
        CancellationToken ct,
        RefreshToken? revokedToken = null)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var accessToken = GenerateJwt(user, roles);
        var (rawRefresh, refreshEntity) = GenerateRefreshToken(user.Id);

        if (revokedToken != null)
            revokedToken.ReplacementToken = refreshEntity;

        _db.RefreshTokens.Add(refreshEntity);
        await _db.SaveChangesAsync(ct);

        return new AuthResponse(
            accessToken,
            rawRefresh,
            DateTime.UtcNow.AddMinutes(GetAccessTokenMinutes()),
            MapToUserInfo(user, roles)
        );
    }

    private string GenerateJwt(ApplicationUser user, IList<string> roles)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Key"] ?? throw new InvalidOperationException("JWT key not configured.")));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email!),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("displayName", user.DisplayName)
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(GetAccessTokenMinutes()),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private (string Raw, RefreshToken Entity) GenerateRefreshToken(string userId)
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var entity = new RefreshToken
        {
            UserId = userId,
            TokenHash = HashToken(raw),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(
                int.TryParse(_config["Jwt:RefreshTokenDays"], out var d) ? d : 30),
            CreatedAtUtc = DateTime.UtcNow
        };
        return (raw, entity);
    }

    private static string HashToken(string raw)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes);
    }

    private int GetAccessTokenMinutes()
        => int.TryParse(_config["Jwt:AccessTokenMinutes"], out var m) ? m : 15;

    private static UserInfoResponse MapToUserInfo(ApplicationUser user, IEnumerable<string> roles)
        => new(user.Id, user.DisplayName, user.Email!, user.PhoneNumber, roles);
}
