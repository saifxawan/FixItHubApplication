namespace FixItHub.Presentation.Client.Services;

public interface INativeNavigationService
{
    Task OpenDiagnosticsAsync();
}

public class NativeNavigationService : INativeNavigationService
{
    private readonly IServiceProvider _services;

    public NativeNavigationService(IServiceProvider services)
    {
        _services = services;
    }

    public async Task OpenDiagnosticsAsync()
    {
        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var page = _services.GetRequiredService<DiagnosticsPage>();
            var mainPage = Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page;
            if (mainPage != null)
                await mainPage.Navigation.PushModalAsync(page);
        });
    }
}
