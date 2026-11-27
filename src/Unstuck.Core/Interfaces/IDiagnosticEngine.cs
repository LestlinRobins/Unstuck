using Unstuck.Core.Models;

namespace Unstuck.Core.Interfaces;

public sealed record DiagnosticProgressUpdate(
    int StepIndex,
    int TotalSteps,
    string StepName,
    ConnectionLayer Layer,
    DiagnosticStatus Status,
    string Message,
    DiagnosticResult? CompletedResult = null);

public enum SimulatedScenario
{
    DnsFailure,
    Healthy,
    GatewayUnreachable,
    CaptivePortal,
    UnstableWifi
}

public interface IDiagnosticEngine
{
    bool IsSimulated { get; }
    Task<NetworkSnapshot> GetCurrentSnapshotAsync(CancellationToken cancellationToken = default);
    Task<DiagnosticSession> RunDiagnosticsAsync(
        SimulatedScenario? scenario = null,
        IProgress<DiagnosticProgressUpdate>? progress = null,
        CancellationToken cancellationToken = default);
}

public sealed class AppSettings
{
    public AppThemePreference Theme { get; set; } = AppThemePreference.System;
    public bool EnableHistory { get; set; } = true;
    public int HistoryRetentionDays { get; set; } = 30;
    public bool AdvancedMode { get; set; }
    public bool RespectReducedMotion { get; set; } = true;
    public int DiagnosticTimeoutSeconds { get; set; } = 10;
    public bool IncludeRouteDiagnostics { get; set; }
    public SimulatedScenario ActiveSimulatedScenario { get; set; } = SimulatedScenario.DnsFailure;
}
