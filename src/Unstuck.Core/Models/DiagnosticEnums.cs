namespace Unstuck.Core.Models;

public enum DiagnosticStatus
{
    Passed,
    Failed,
    Warning,
    Skipped,
    Inconclusive,
    Running
}

public enum ConnectionOverallState
{
    Connected,
    LimitedConnection,
    NoInternet,
    Investigating,
    Unstable,
    UnableToDetermine
}

public enum DiagnosticConfidence
{
    High,
    Medium,
    Low,
    Inconclusive
}

public enum ConnectionLayer
{
    Device,
    LocalNetwork,
    Gateway,
    Dns,
    Internet,
    Https
}

public enum TroubleshootingActionKind
{
    Informational,
    UserInstruction,
    AppAction,
    AdminRequired
}

public enum AppThemePreference
{
    System,
    Light,
    Dark
}
