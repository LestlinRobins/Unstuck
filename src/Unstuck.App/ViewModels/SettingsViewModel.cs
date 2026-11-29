using CommunityToolkit.Mvvm.ComponentModel;
using Unstuck.App.Services;
using Unstuck.Core.Models;
using Unstuck.Core.Storage;

namespace Unstuck.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly IThemeService _themeService;
    private readonly ISettingsService _settingsService;
    private readonly SharedAppState _state;
    private readonly bool _isInitializing;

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

    public string AppVersion => "0.1.0";

    public SettingsViewModel(IThemeService themeService, ISettingsService settingsService, SharedAppState state)
    {
        _themeService = themeService;
        _settingsService = settingsService;
        _state = state;

        _isInitializing = true;
        SelectedThemeIndex = (int)_state.Settings.Theme;
        EnableHistory = _state.Settings.EnableHistory;
        AdvancedMode = _state.Settings.AdvancedMode;
        RespectReducedMotion = _state.Settings.RespectReducedMotion;
        IncludeRouteDiagnostics = _state.Settings.IncludeRouteDiagnostics;
        DiagnosticTimeoutSeconds = _state.Settings.DiagnosticTimeoutSeconds;
        _isInitializing = false;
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
        if (!_isInitializing) _settingsService.Save(_state.Settings);
    }

    partial void OnEnableHistoryChanged(bool value)
    {
        _state.Settings.EnableHistory = value;
        if (!_isInitializing) _settingsService.Save(_state.Settings);
    }

    partial void OnAdvancedModeChanged(bool value)
    {
        _state.Settings.AdvancedMode = value;
        if (!_isInitializing) _settingsService.Save(_state.Settings);
    }

    partial void OnRespectReducedMotionChanged(bool value)
    {
        _state.Settings.RespectReducedMotion = value;
        if (!_isInitializing) _settingsService.Save(_state.Settings);
    }

    partial void OnIncludeRouteDiagnosticsChanged(bool value)
    {
        _state.Settings.IncludeRouteDiagnostics = value;
        if (!_isInitializing) _settingsService.Save(_state.Settings);
    }

    partial void OnDiagnosticTimeoutSecondsChanged(int value)
    {
        _state.Settings.DiagnosticTimeoutSeconds = value;
        if (!_isInitializing) _settingsService.Save(_state.Settings);
    }
}
