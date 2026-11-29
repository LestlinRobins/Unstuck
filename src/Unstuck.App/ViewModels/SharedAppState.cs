using CommunityToolkit.Mvvm.ComponentModel;
using Unstuck.Core.Interfaces;
using Unstuck.Core.Models;
using Unstuck.Core.Storage;

namespace Unstuck.App.ViewModels;

/// <summary>
/// Scoped application state shared across pages via dependency injection.
/// </summary>
public sealed partial class SharedAppState : ObservableObject
{
    public AppSettings Settings { get; }

    public SharedAppState(ISettingsService settingsService)
    {
        Settings = settingsService.Load();
    }

    [ObservableProperty]
    private DiagnosticSession? _latestSession;

    [ObservableProperty]
    private NetworkSnapshot? _currentSnapshot;

    [ObservableProperty]
    private bool _isDiagnosticRunning;

    public event EventHandler<DiagnosticSession>? SessionCompleted;

    public void PublishSession(DiagnosticSession session)
    {
        LatestSession = session;
        CurrentSnapshot = session.Snapshot;
        SessionCompleted?.Invoke(this, session);
    }
}
