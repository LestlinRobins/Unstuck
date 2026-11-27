using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Unstuck.App.Services;
using Unstuck.Core.Interfaces;
using Unstuck.Core.Mocks;
using Unstuck.Core.Models;

namespace Unstuck.App.ViewModels;

public sealed partial class ConnectionNodeViewModel : ObservableObject
{
    public ConnectionLayer Layer { get; }
    public string Label { get; }
    public string Glyph { get; }

    [ObservableProperty]
    private DiagnosticStatus _status = DiagnosticStatus.Inconclusive;

    [ObservableProperty]
    private string _statusText = "Ready";

    [ObservableProperty]
    private bool _isActive;

    public ConnectionNodeViewModel(ConnectionLayer layer, string label, string glyph)
    {
        Layer = layer;
        Label = label;
        Glyph = glyph;
    }
}

public sealed partial class HomeViewModel : ObservableObject
{
    private readonly IDiagnosticEngine _engine;
    private readonly IHistoryService _history;
    private readonly INavigationService _navigation;
    private readonly SharedAppState _state;
    private CancellationTokenSource? _cts;

    public ObservableCollection<ConnectionNodeViewModel> Nodes { get; } =
    [
        new(ConnectionLayer.Device, "This PC", "\uE7F4"),
        new(ConnectionLayer.LocalNetwork, "Local Network", "\uE968"),
        new(ConnectionLayer.Gateway, "Router", "\uE839"),
        new(ConnectionLayer.Dns, "DNS", "\uE774"),
        new(ConnectionLayer.Internet, "Internet", "\uE774")
    ];

    [ObservableProperty]
    private ConnectionOverallState _overallState = ConnectionOverallState.Connected;

    [ObservableProperty]
    private string _headline = "Ready to check your connection";

    [ObservableProperty]
    private string _subheadline = "Run a quick, local diagnostic to see what's wrong and whether it's on your end.";

    [ObservableProperty]
    private string _isItJustMeSummary = string.Empty;

    [ObservableProperty]
    private string _statusBadgeText = "Ready";

    [ObservableProperty]
    private DiagnosticStatus _statusBadgeKind = DiagnosticStatus.Inconclusive;

    [ObservableProperty]
    private bool _isInvestigating;

    [ObservableProperty]
    private double _progressPercent;

    [ObservableProperty]
    private string _progressMessage = string.Empty;

    [ObservableProperty]
    private string _primaryButtonText = "Check my connection";

    [ObservableProperty]
    private string _connectionTypeText = "Wi-Fi";

    [ObservableProperty]
    private string _networkNameText = "HomeNetwork-5G";

    [ObservableProperty]
    private string _signalText = "88% (5 GHz)";

    [ObservableProperty]
    private string _gatewayQuickStatus = "Not checked yet";

    [ObservableProperty]
    private string _dnsQuickStatus = "Not checked yet";

    [ObservableProperty]
    private string _internetQuickStatus = "Not checked yet";

    [ObservableProperty]
    private Finding? _primaryFinding;

    [ObservableProperty]
    private bool _hasSessionResult;

    public bool IsSimulated => _engine.IsSimulated;

    public HomeViewModel(
        IDiagnosticEngine engine,
        IHistoryService history,
        INavigationService navigation,
        SharedAppState state)
    {
        _engine = engine;
        _history = history;
        _navigation = navigation;
        _state = state;

        _ = LoadInitialSnapshotAsync();
    }

    private async Task LoadInitialSnapshotAsync()
    {
        try
        {
            var snapshot = await _engine.GetCurrentSnapshotAsync();
            _state.CurrentSnapshot = snapshot;
            ApplySnapshot(snapshot);
        }
        catch
        {
            // Keep safe defaults if initial snapshot fails
        }
    }

    private void ApplySnapshot(NetworkSnapshot snapshot)
    {
        ConnectionTypeText = snapshot.ConnectionType;
        NetworkNameText = string.IsNullOrWhiteSpace(snapshot.Ssid) ? snapshot.AdapterName : snapshot.Ssid;
        SignalText = snapshot.SignalQualityPercent.HasValue
            ? $"{snapshot.SignalQualityPercent}%{(string.IsNullOrWhiteSpace(snapshot.Band) ? "" : $" ({snapshot.Band})")}"
            : snapshot.LinkSpeedMbps.HasValue ? $"{snapshot.LinkSpeedMbps} Mbps" : "Available";
    }

    [RelayCommand]
    private async Task PrimaryActionAsync()
    {
        if (IsInvestigating)
        {
            _cts?.Cancel();
            return;
        }

        _cts = new CancellationTokenSource();
        IsInvestigating = true;
        _state.IsDiagnosticRunning = true;
        PrimaryButtonText = "Cancel check";
        OverallState = ConnectionOverallState.Investigating;
        StatusBadgeText = "Investigating";
        StatusBadgeKind = DiagnosticStatus.Running;
        Headline = "Checking your connection…";
        Subheadline = "Testing each layer from your PC to the internet.";
        ProgressPercent = 5;
        PrimaryFinding = null;
        HasSessionResult = false;

        foreach (var node in Nodes)
        {
            node.Status = DiagnosticStatus.Inconclusive;
            node.StatusText = "Pending";
            node.IsActive = false;
        }

        var progress = new Progress<DiagnosticProgressUpdate>(update =>
        {
            ProgressPercent = (double)update.StepIndex / update.TotalSteps * 100.0;
            ProgressMessage = update.Message;

            var targetLayer = update.Layer == ConnectionLayer.Https ? ConnectionLayer.Internet : update.Layer;
            var node = Nodes.FirstOrDefault(n => n.Layer == targetLayer);
            if (node is not null)
            {
                foreach (var n in Nodes) n.IsActive = false;
                node.IsActive = update.Status == DiagnosticStatus.Running;
                node.Status = update.Status;
                node.StatusText = update.Status switch
                {
                    DiagnosticStatus.Running => "Checking…",
                    DiagnosticStatus.Passed => "Healthy",
                    DiagnosticStatus.Warning => "Warning",
                    DiagnosticStatus.Failed => "Issue",
                    DiagnosticStatus.Skipped => "Skipped",
                    _ => "Unknown"
                };
            }
        });

        try
        {
            var session = await _engine.RunDiagnosticsAsync(
                _state.Settings.ActiveSimulatedScenario,
                progress,
                _cts.Token);

            ApplyCompletedSession(session);
            if (_state.Settings.EnableHistory)
            {
                _history.AddSession(session);
            }
            _state.PublishSession(session);
        }
        catch (OperationCanceledException)
        {
            OverallState = ConnectionOverallState.UnableToDetermine;
            StatusBadgeText = "Cancelled";
            StatusBadgeKind = DiagnosticStatus.Inconclusive;
            Headline = "Diagnostic check cancelled";
            Subheadline = "You can run a new check anytime.";
            ProgressMessage = string.Empty;
        }
        finally
        {
            foreach (var n in Nodes) n.IsActive = false;
            IsInvestigating = false;
            _state.IsDiagnosticRunning = false;
            PrimaryButtonText = "Check again";
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void ApplyCompletedSession(DiagnosticSession session)
    {
        ApplySnapshot(session.Snapshot);
        OverallState = session.OverallState;
        Headline = session.Headline;
        Subheadline = session.Subheadline;
        IsItJustMeSummary = session.IsItJustMeSummary;
        HasSessionResult = true;
        PrimaryFinding = session.Findings.FirstOrDefault();

        (StatusBadgeText, StatusBadgeKind) = session.OverallState switch
        {
            ConnectionOverallState.Connected => ("Connected", DiagnosticStatus.Passed),
            ConnectionOverallState.LimitedConnection => ("Limited connection", DiagnosticStatus.Warning),
            ConnectionOverallState.NoInternet => ("No internet", DiagnosticStatus.Failed),
            ConnectionOverallState.Unstable => ("Unstable", DiagnosticStatus.Warning),
            _ => ("Inconclusive", DiagnosticStatus.Inconclusive)
        };

        GatewayQuickStatus = GetLayerSummary(session, ConnectionLayer.Gateway);
        DnsQuickStatus = GetLayerSummary(session, ConnectionLayer.Dns);
        InternetQuickStatus = GetLayerSummary(session, ConnectionLayer.Internet);
    }

    private static string GetLayerSummary(DiagnosticSession session, ConnectionLayer layer)
    {
        var r = session.Results.FirstOrDefault(x => x.Layer == layer);
        return r is null ? "Not checked" : r.Status switch
        {
            DiagnosticStatus.Passed => "Healthy",
            DiagnosticStatus.Warning => "Attention needed",
            DiagnosticStatus.Failed => "Failed",
            DiagnosticStatus.Skipped => "Skipped",
            _ => "Inconclusive"
        };
    }

    [RelayCommand]
    private void ViewDiagnostics() => _navigation.NavigateTo("Diagnostics");
}
