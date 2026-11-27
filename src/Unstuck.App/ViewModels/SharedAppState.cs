using CommunityToolkit.Mvvm.ComponentModel;
using Unstuck.Core.Interfaces;
using Unstuck.Core.Models;

namespace Unstuck.App.ViewModels;

/// <summary>
/// Scoped application state shared across pages via dependency injection.
/// </summary>
public sealed partial class SharedAppState : ObservableObject
{
    public AppSettings Settings { get; } = new();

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
