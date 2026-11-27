using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Unstuck.App.Services;
using Unstuck.Core.Interfaces;
using Unstuck.Core.Models;

namespace Unstuck.App.ViewModels;

public sealed partial class DiagnosticsViewModel : ObservableObject
{
    private readonly IDiagnosticEngine _engine;
    private readonly ITroubleshootingService _troubleshooting;
    private readonly IConsentDialogService _consentDialog;
    private readonly IReportExportService _reportExport;
    private readonly SharedAppState _state;

    public ObservableCollection<DiagnosticResult> Results { get; } = [];
    public ObservableCollection<Finding> Findings { get; } = [];

    [ObservableProperty]
    private string _sessionHeadline = "No diagnostic run yet";

    [ObservableProperty]
    private string _sessionSubheadline = "Run a check from Home to investigate your connection.";

    [ObservableProperty]
    private bool _hasResults;

    [ObservableProperty]
    private bool _hasFindings;

    [ObservableProperty]
    private bool _isAdvancedMode;

    [ObservableProperty]
    private int _selectedScenarioIndex;

    [ObservableProperty]
    private string? _actionFeedbackMessage;

    [ObservableProperty]
    private bool _hasActionFeedback;

    [ObservableProperty]
    private bool _isActionRunning;

    partial void OnActionFeedbackMessageChanged(string? value)
    {
        HasActionFeedback = !string.IsNullOrWhiteSpace(value);
    }

    public bool IsSimulated => _engine.IsSimulated;

    public IReadOnlyList<string> ScenarioNames { get; } =
    [
        "DNS Failure (Simulated)",
        "Healthy Connection (Simulated)",
        "Router Unreachable (Simulated)",
        "Captive Portal (Simulated)",
        "Unstable Wi-Fi (Simulated)"
    ];

    public DiagnosticsViewModel(
        IDiagnosticEngine engine,
        ITroubleshootingService troubleshooting,
        IConsentDialogService consentDialog,
        IReportExportService reportExport,
        SharedAppState state)
    {
        _engine = engine;
        _troubleshooting = troubleshooting;
        _consentDialog = consentDialog;
        _reportExport = reportExport;
        _state = state;
        IsAdvancedMode = _state.Settings.AdvancedMode;
        SelectedScenarioIndex = (int)_state.Settings.ActiveSimulatedScenario;

        _state.SessionCompleted += (_, session) => LoadSession(session);
        if (_state.LatestSession is not null)
        {
            LoadSession(_state.LatestSession);
        }
    }

    partial void OnSelectedScenarioIndexChanged(int value)
    {
        if (value >= 0 && Enum.IsDefined(typeof(SimulatedScenario), value))
        {
            _state.Settings.ActiveSimulatedScenario = (SimulatedScenario)value;
        }
    }

    partial void OnIsAdvancedModeChanged(bool value)
    {
        _state.Settings.AdvancedMode = value;
    }

    [RelayCommand]
    private async Task RunSelectedScenarioAsync()
    {
        var session = await _engine.RunDiagnosticsAsync(_state.Settings.ActiveSimulatedScenario);
        _state.PublishSession(session);
    }

    [RelayCommand]
    private async Task ExportReportAsync()
    {
        if (_state.LatestSession is null)
        {
            return;
        }

        var feedback = await _reportExport.ShowExportDialogAsync(_state.LatestSession);
        if (!string.IsNullOrWhiteSpace(feedback))
        {
            ActionFeedbackMessage = feedback;
        }
    }

    [RelayCommand]
    private async Task ExecuteActionAsync(TroubleshootingAction? action)
    {
        if (action is null || IsActionRunning)
        {
            return;
        }

        var approved = await _consentDialog.ConfirmActionAsync(action);
        if (!approved)
        {
            ActionFeedbackMessage = $"Cancelled: {action.Title}. No changes were made.";
            return;
        }

        IsActionRunning = true;
        ActionFeedbackMessage = $"Running \"{action.Title}\"…";

        try
        {
            var result = await _troubleshooting.ExecuteActionAsync(action);
            ActionFeedbackMessage = result.Message;

            if (result.Succeeded && result.ShouldReRunDiagnostics)
            {
                ActionFeedbackMessage = $"{result.Message} Re-checking your connection…";
                var updatedSession = await _engine.RunDiagnosticsAsync(_state.Settings.ActiveSimulatedScenario);
                _state.PublishSession(updatedSession);
                ActionFeedbackMessage = $"{result.Message} Connection re-checked.";
            }
        }
        finally
        {
            IsActionRunning = false;
        }
    }

    private void LoadSession(DiagnosticSession session)
    {
        SessionHeadline = session.Headline;
        SessionSubheadline = session.Subheadline;
        Results.Clear();
        foreach (var r in session.Results) Results.Add(r);

        Findings.Clear();
        foreach (var f in session.Findings) Findings.Add(f);

        HasResults = Results.Count > 0;
        HasFindings = Findings.Count > 0;
    }
}
