using CommunityToolkit.Mvvm.ComponentModel;
using Unstuck.Core.Models;

namespace Unstuck.App.ViewModels;

public sealed partial class ConnectionDetailsViewModel : ObservableObject
{
    private readonly SharedAppState _state;

    [ObservableProperty]
    private NetworkSnapshot _snapshot = new();

    [ObservableProperty]
    private string _dnsServersDisplay = "—";

    [ObservableProperty]
    private string _signalDisplay = "—";

    [ObservableProperty]
    private string _dhcpDisplay = "—";

    [ObservableProperty]
    private string _linkSpeedDisplay = "—";

    public ConnectionDetailsViewModel(SharedAppState state)
    {
        _state = state;
        _state.SessionCompleted += (_, session) => ApplySnapshot(session.Snapshot);
        if (_state.CurrentSnapshot is not null)
        {
            ApplySnapshot(_state.CurrentSnapshot);
        }
    }

    public void RefreshFromState()
    {
        if (_state.CurrentSnapshot is not null)
        {
            ApplySnapshot(_state.CurrentSnapshot);
        }
    }

    private void ApplySnapshot(NetworkSnapshot snapshot)
    {
        Snapshot = snapshot;
        DnsServersDisplay = snapshot.DnsServers.Count > 0 ? string.Join(", ", snapshot.DnsServers) : "None configured";
        SignalDisplay = snapshot.SignalQualityPercent.HasValue
            ? $"{snapshot.SignalQualityPercent}% ({snapshot.Band ?? "Unknown band"})"
            : "Not applicable";
        DhcpDisplay = snapshot.IsDhcpEnabled ? "Enabled (Automatic)" : "Disabled (Static)";
        LinkSpeedDisplay = snapshot.LinkSpeedMbps.HasValue ? $"{snapshot.LinkSpeedMbps} Mbps" : "Unavailable";
    }
}
