using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Unstuck.Core.Mocks;
using Unstuck.Core.Models;

namespace Unstuck.App.ViewModels;

public sealed partial class HistoryViewModel : ObservableObject
{
    private readonly IHistoryService _history;
    private readonly SharedAppState _state;

    public ObservableCollection<DiagnosticSession> Sessions { get; } = [];

    [ObservableProperty]
    private bool _hasSessions;

    public HistoryViewModel(IHistoryService history, SharedAppState state)
    {
        _history = history;
        _state = state;
        _state.SessionCompleted += (_, _) => Refresh();
        Refresh();
    }

    [RelayCommand]
    public void Refresh()
    {
        Sessions.Clear();
        foreach (var s in _history.GetSessions())
        {
            Sessions.Add(s);
        }
        HasSessions = Sessions.Count > 0;
    }

    [RelayCommand]
    private void ClearHistory()
    {
        _history.Clear();
        Refresh();
    }
}
