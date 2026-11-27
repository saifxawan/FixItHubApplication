namespace FixItHub.Presentation.Client.Services;

public interface ITokenStorageService
{
    Task SaveTokensAsync(string accessToken, string refreshToken, DateTime expiresAtUtc, string userId, string displayName, string email, IEnumerable<string> roles);
    Task<string?> GetAccessTokenAsync();
    Task<string?> GetRefreshTokenAsync();
    Task<string?> GetUserIdAsync();
    Task<string?> GetDisplayNameAsync();
    Task<string?> GetEmailAsync();
    Task<IReadOnlyList<string>> GetRolesAsync();
    Task ClearAsync();
}

public class SecureTokenStorageService : ITokenStorageService
{
    private const string AccessKey = "fixithub_access_token";
    private const string RefreshKey = "fixithub_refresh_token";
    private const string ExpiresKey = "fixithub_expires_utc";
    private const string UserIdKey = "fixithub_user_id";
    private const string DisplayNameKey = "fixithub_display_name";
    private const string EmailKey = "fixithub_email";
    private const string RolesKey = "fixithub_roles";

    public async Task SaveTokensAsync(string accessToken, string refreshToken, DateTime expiresAtUtc,
        string userId, string displayName, string email, IEnumerable<string> roles)
    {
        await SetAsync(AccessKey, accessToken);
        await SetAsync(RefreshKey, refreshToken);
        await SetAsync(ExpiresKey, expiresAtUtc.ToString("O"));
        await SetAsync(UserIdKey, userId);
        await SetAsync(DisplayNameKey, displayName);
        await SetAsync(EmailKey, email);
        await SetAsync(RolesKey, string.Join(",", roles));
    }

    public Task<string?> GetAccessTokenAsync() => GetAsync(AccessKey);
    public Task<string?> GetRefreshTokenAsync() => GetAsync(RefreshKey);
    public Task<string?> GetUserIdAsync() => GetAsync(UserIdKey);
    public Task<string?> GetDisplayNameAsync() => GetAsync(DisplayNameKey);
    public Task<string?> GetEmailAsync() => GetAsync(EmailKey);

    public async Task<IReadOnlyList<string>> GetRolesAsync()
    {
        var raw = await GetAsync(RolesKey);
        if (string.IsNullOrWhiteSpace(raw)) return Array.Empty<string>();
        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public Task ClearAsync()
    {
        Remove(AccessKey);
        Remove(RefreshKey);
        Remove(ExpiresKey);
        Remove(UserIdKey);
        Remove(DisplayNameKey);
        Remove(EmailKey);
        Remove(RolesKey);
        return Task.CompletedTask;
    }

    private static async Task SetAsync(string key, string value)
    {
        try { await SecureStorage.Default.SetAsync(key, value); }
        catch { Preferences.Default.Set(key, value); }
    }

    private static async Task<string?> GetAsync(string key)
    {
        try
        {
            var val = await SecureStorage.Default.GetAsync(key);
            if (!string.IsNullOrEmpty(val)) return val;
        }
        catch { }
        return Preferences.Default.Get<string?>(key, null);
    }

    private static void Remove(string key)
    {
        try { SecureStorage.Default.Remove(key); } catch { }
        try { Preferences.Default.Remove(key); } catch { }
    }
}

