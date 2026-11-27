using FixItHub.Presentation.Client.Data;
using FixItHub.Presentation.Client.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FixItHub.Presentation.Client;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        // Base API URL (Android emulator uses 10.0.2.2; Windows desktop uses localhost:5050)
        var apiBaseUrl = DeviceInfo.Platform == DevicePlatform.Android
            ? "http://10.0.2.2:5050/"
            : "http://localhost:5050/";

        // Local SQLite cache and durable queue
        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "fixithub_local.db");
        builder.Services.AddDbContextFactory<LocalDbContext>(opt => opt.UseSqlite($"Data Source={dbPath}"));
        builder.Services.AddScoped<LocalDbContext>(sp =>
            sp.GetRequiredService<IDbContextFactory<LocalDbContext>>().CreateDbContext());

        // Auth & Connectivity
        builder.Services.AddAuthorizationCore();
        builder.Services.AddSingleton<ITokenStorageService, SecureTokenStorageService>();
        builder.Services.AddSingleton<AuthStateProvider>();
        builder.Services.AddSingleton<AuthenticationStateProvider>(sp => sp.GetRequiredService<AuthStateProvider>());
        builder.Services.AddSingleton<IConnectivityService, MauiConnectivityService>();
        builder.Services.AddTransient<AuthHttpMessageHandler>();

        // Named HttpClient for refresh (bypasses AuthHttpMessageHandler to prevent loops)
        builder.Services.AddHttpClient("FixItHubAuth", client => client.BaseAddress = new Uri(apiBaseUrl));

        // Typed ApiClientService with AuthHttpMessageHandler
        builder.Services.AddHttpClient<ApiClientService>(client => client.BaseAddress = new Uri(apiBaseUrl))
            .AddHttpMessageHandler<AuthHttpMessageHandler>();

        builder.Services.AddScoped<LocalSyncService>();
        builder.Services.AddScoped<ISyncQueue>(sp => sp.GetRequiredService<LocalSyncService>());
        builder.Services.AddScoped<ApiRequestReader>();
        builder.Services.AddScoped<CachedRequestReader>();

        // Native MAUI Diagnostics Page
        builder.Services.AddTransient<DiagnosticsPage>();
        builder.Services.AddSingleton<INativeNavigationService, NativeNavigationService>();

        return builder.Build();
    }
}
