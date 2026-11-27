using FixItHub.Presentation.Client.Services;

namespace FixItHub.Presentation.Client;

public partial class DiagnosticsPage : ContentPage
{
    private readonly IConnectivityService _connectivity;
    private readonly ApiClientService _api;

    public DiagnosticsPage(IConnectivityService connectivity, ApiClientService api)
    {
        InitializeComponent();
        _connectivity = connectivity;
        _api = api;
        LoadDiagnostics();
    }

    private void LoadDiagnostics()
    {
        AppNameLabel.Text = $"App: {AppInfo.Current.Name} v{AppInfo.Current.VersionString} (Build {AppInfo.Current.BuildString})";
        PlatformLabel.Text = $"Platform: {DeviceInfo.Current.Platform} {DeviceInfo.Current.VersionString}";
        DeviceLabel.Text = $"Device: {DeviceInfo.Current.Manufacturer} {DeviceInfo.Current.Model} ({DeviceInfo.Current.Idiom})";
        ConnectivityLabel.Text = $"Connectivity: {_connectivity.ConnectionStatusText}";
        ApiUrlLabel.Text = $"API Base Address: {_api.BaseAddress}";
        DbPathLabel.Text = $"Local SQLite: {Path.Combine(FileSystem.AppDataDirectory, "fixithub_local.db")}";
    }

    private async void OnReturnClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}
