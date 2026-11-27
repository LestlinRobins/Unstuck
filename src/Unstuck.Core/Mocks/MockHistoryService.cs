using Unstuck.Core.Interfaces;
using Unstuck.Core.Models;

namespace Unstuck.Core.Mocks;

public interface IHistoryService
{
    IReadOnlyList<DiagnosticSession> GetSessions();
    void AddSession(DiagnosticSession session);
    void Clear();
}

public sealed class InMemoryHistoryService : IHistoryService
{
    private readonly List<DiagnosticSession> _sessions = [];

    public InMemoryHistoryService()
    {
        // Seed two explicitly simulated sample sessions so the History page feels alive in Phase 1.
        _sessions.Add(new DiagnosticSession
        {
            SessionId = Guid.NewGuid(),
            StartedAt = DateTimeOffset.Now.AddHours(-3),
            CompletedAt = DateTimeOffset.Now.AddHours(-3).AddSeconds(2.4),
            OverallState = ConnectionOverallState.Connected,
            Headline = "Everything looks good",
            Subheadline = "Your computer is connected to Wi-Fi and reaching the internet normally.",
            IsSimulated = true,
            ScenarioLabel = nameof(SimulatedScenario.Healthy),
            Snapshot = new NetworkSnapshot
            {
                AdapterName = "Intel(R) Wi-Fi 6E AX211 160MHz",
                ConnectionType = "Wi-Fi",
                Ssid = "HomeNetwork-5G",
                SignalQualityPercent = 91,
                Band = "5 GHz",
                IsSimulated = true
            }
        });
    }

    public IReadOnlyList<DiagnosticSession> GetSessions() => _sessions.AsReadOnly();

    public void AddSession(DiagnosticSession session)
    {
        _sessions.Insert(0, session);
    }

    public void Clear() => _sessions.Clear();
}
