namespace FixItHub.Presentation.Client.Services;

public interface IConnectivityService
{
    bool IsOnline { get; }
    string ConnectionStatusText { get; }
    event Action<bool>? ConnectivityChanged;
}

public class MauiConnectivityService : IConnectivityService, IDisposable
{
    public MauiConnectivityService()
    {
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
    }

    public bool IsOnline =>
        Connectivity.Current.NetworkAccess == NetworkAccess.Internet ||
        Connectivity.Current.NetworkAccess == NetworkAccess.ConstrainedInternet ||
        Connectivity.Current.NetworkAccess == NetworkAccess.Local;

    public string ConnectionStatusText => IsOnline
        ? $"Online ({Connectivity.Current.NetworkAccess})"
        : $"Offline ({Connectivity.Current.NetworkAccess})";

    public event Action<bool>? ConnectivityChanged;

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
        => ConnectivityChanged?.Invoke(IsOnline);

    public void Dispose() => Connectivity.Current.ConnectivityChanged -= OnConnectivityChanged;
}

