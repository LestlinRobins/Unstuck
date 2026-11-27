namespace Unstuck.Core.Models;

public sealed class Finding
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string PlainLanguageExplanation { get; init; }
    public required string LikelyCause { get; init; }
    public IReadOnlyList<string> Evidence { get; init; } = [];
    public DiagnosticConfidence Confidence { get; init; } = DiagnosticConfidence.Medium;
    public string RecommendedNextStep { get; init; } = string.Empty;
    public string TechnicalExplanation { get; init; } = string.Empty;
    public DiagnosticStatus Severity { get; init; } = DiagnosticStatus.Warning;
    public IReadOnlyList<TroubleshootingAction> Actions { get; init; } = [];
}

public sealed class NetworkSnapshot
{
    public string AdapterName { get; init; } = "Unknown Adapter";
    public string ConnectionType { get; init; } = "Unknown";
    public string? Ssid { get; init; }
    public int? SignalQualityPercent { get; init; }
    public string? Band { get; init; }
    public string? LocalIpAddress { get; init; }
    public string? SubnetMask { get; init; }
    public string? DefaultGateway { get; init; }
    public IReadOnlyList<string> DnsServers { get; init; } = [];
    public bool IsDhcpEnabled { get; init; }
    public string? Ipv6Address { get; init; }
    public int? LinkSpeedMbps { get; init; }
    public bool IsSimulated { get; init; }
}

public sealed class DiagnosticSession
{
    public Guid SessionId { get; init; } = Guid.NewGuid();
    public DateTimeOffset StartedAt { get; init; } = DateTimeOffset.Now;
    public DateTimeOffset? CompletedAt { get; init; }
    public ConnectionOverallState OverallState { get; init; }
    public string Headline { get; init; } = string.Empty;
    public string Subheadline { get; init; } = string.Empty;
    public string IsItJustMeSummary { get; init; } = string.Empty;
    public bool IsSimulated { get; init; }
    public string? ScenarioLabel { get; init; }
    public NetworkSnapshot Snapshot { get; init; } = new();
    public IReadOnlyList<DiagnosticResult> Results { get; init; } = [];
    public IReadOnlyList<Finding> Findings { get; init; } = [];
}
