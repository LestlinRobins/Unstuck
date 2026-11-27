using CommunityToolkit.Mvvm.ComponentModel;
using Unstuck.App.Services;
using Unstuck.Core.Models;

namespace Unstuck.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly IThemeService _themeService;
    private readonly SharedAppState _state;

    [ObservableProperty]
    private int _selectedThemeIndex;

    [ObservableProperty]
    private bool _enableHistory;

    [ObservableProperty]
    private bool _advancedMode;

    [ObservableProperty]
    private bool _respectReducedMotion;

    [ObservableProperty]
    private bool _includeRouteDiagnostics;

    [ObservableProperty]
    private int _diagnosticTimeoutSeconds;

    public string AppVersion => "0.1.0-phase1 (UI Foundation)";

    public SettingsViewModel(IThemeService themeService, SharedAppState state)
    {
        _themeService = themeService;
        _state = state;

        SelectedThemeIndex = (int)_state.Settings.Theme;
        EnableHistory = _state.Settings.EnableHistory;
        AdvancedMode = _state.Settings.AdvancedMode;
        RespectReducedMotion = _state.Settings.RespectReducedMotion;
        IncludeRouteDiagnostics = _state.Settings.IncludeRouteDiagnostics;
        DiagnosticTimeoutSeconds = _state.Settings.DiagnosticTimeoutSeconds;
    }

    partial void OnSelectedThemeIndexChanged(int value)
    {
        var pref = value switch
        {
            1 => AppThemePreference.Light,
            2 => AppThemePreference.Dark,
            _ => AppThemePreference.System
        };
        _state.Settings.Theme = pref;
        _themeService.SetTheme(pref);
    }

    partial void OnEnableHistoryChanged(bool value) => _state.Settings.EnableHistory = value;
    partial void OnAdvancedModeChanged(bool value) => _state.Settings.AdvancedMode = value;
    partial void OnRespectReducedMotionChanged(bool value) => _state.Settings.RespectReducedMotion = value;
    partial void OnIncludeRouteDiagnosticsChanged(bool value) => _state.Settings.IncludeRouteDiagnostics = value;
    partial void OnDiagnosticTimeoutSecondsChanged(int value) => _state.Settings.DiagnosticTimeoutSeconds = value;
}
