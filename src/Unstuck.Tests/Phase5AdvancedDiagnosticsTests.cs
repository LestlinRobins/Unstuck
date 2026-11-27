using Unstuck.Core.Diagnosis;
using Unstuck.Core.Interfaces;
using Unstuck.Core.Models;
using Xunit;

namespace Unstuck.Tests;

public class Phase5AdvancedDiagnosticsTests
{
    private readonly RulesBasedDiagnosisInterpreter _interpreter = new();

    private static NetworkSnapshot HealthySnapshot() => new()
    {
        AdapterName = "Intel Wi-Fi 6E",
        ConnectionType = "Wi-Fi",
        Ssid = "Home-5G",
        SignalQualityPercent = 85,
        Band = "5 GHz",
        LocalIpAddress = "192.168.1.42",
        DefaultGateway = "192.168.1.1",
        DnsServers = ["192.168.1.1"],
        IsDhcpEnabled = true
    };

    [Fact]
    public void External_Packet_Loss_Reports_Unstable()
    {
        var bundle = new DiagnosticEvidenceBundle(
            HealthySnapshot(),
            HasActiveAdapter: true,
            HasValidLocalIp: true,
            IsApipaAddress: false,
            Gateway: new GatewayCheckResult(true, 3, 3, 2, null),
            Dns: new DnsCheckResult([new DnsDomainResult("example.com", true, 14, 1, null)]),
            Internet: new InternetCheckResult(true, 20, false, null, null),
            Https: new HttpsCheckResult(true, 28, false, null),
            Stability: new StabilityCheckResult(6, 4, 33.3, 18, 25, 40, 8, "1.1.1.1"));

        var outcome = _interpreter.Interpret(bundle);

        Assert.Equal(ConnectionOverallState.Unstable, outcome.OverallState);
        Assert.Single(outcome.Findings);
        Assert.Contains("packet loss", outcome.Findings[0].Evidence[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void High_Jitter_Reports_Unstable()
    {
        var bundle = new DiagnosticEvidenceBundle(
            HealthySnapshot(),
            HasActiveAdapter: true,
            HasValidLocalIp: true,
            IsApipaAddress: false,
            Gateway: new GatewayCheckResult(true, 3, 3, 2, null),
            Dns: new DnsCheckResult([new DnsDomainResult("example.com", true, 14, 1, null)]),
            Internet: new InternetCheckResult(true, 20, false, null, null),
            Https: new HttpsCheckResult(true, 28, false, null),
            Stability: new StabilityCheckResult(6, 6, 0.0, 15, 45, 140, 68.5, "1.1.1.1"));

        var outcome = _interpreter.Interpret(bundle);

        Assert.Equal(ConnectionOverallState.Unstable, outcome.OverallState);
        Assert.Single(outcome.Findings);
        Assert.Contains("jitter", outcome.Findings[0].Evidence[0], StringComparison.OrdinalIgnoreCase);
    }
}
