using Unstuck.Core.Diagnosis;
using Unstuck.Core.Interfaces;
using Unstuck.Core.Models;
using Xunit;

namespace Unstuck.Tests;

public class DiagnosisInterpreterTests
{
    private readonly RulesBasedDiagnosisInterpreter _interpreter = new();

    private static NetworkSnapshot HealthySnapshot(int? signal = 88) => new()
    {
        AdapterName = "Intel Wi-Fi 6E",
        ConnectionType = "Wi-Fi",
        Ssid = "Home-5G",
        SignalQualityPercent = signal,
        LocalIpAddress = "192.168.1.42",
        DefaultGateway = "192.168.1.1",
        DnsServers = ["192.168.1.1"],
        IsDhcpEnabled = true
    };

    [Fact]
    public void Gateway_Icmp_Blocked_But_Internet_And_Dns_Work_Reports_Connected()
    {
        var bundle = new DiagnosticEvidenceBundle(
            HealthySnapshot(),
            HasActiveAdapter: true,
            HasValidLocalIp: true,
            IsApipaAddress: false,
            Gateway: new GatewayCheckResult(false, 3, 0, null, "TimedOut"),
            Dns: new DnsCheckResult([
                new DnsDomainResult("example.com", true, 12, 1, null),
                new DnsDomainResult("cloudflare.com", true, 14, 1, null)
            ]),
            Internet: new InternetCheckResult(true, 18, false, null, null),
            Https: new HttpsCheckResult(true, 25, false, null));

        var outcome = _interpreter.Interpret(bundle);

        Assert.Equal(ConnectionOverallState.Connected, outcome.OverallState);
        Assert.Empty(outcome.Findings);
    }

    [Fact]
    public void Partial_Dns_Failure_Reports_Unstable_With_Low_Confidence()
    {
        var bundle = new DiagnosticEvidenceBundle(
            HealthySnapshot(),
            HasActiveAdapter: true,
            HasValidLocalIp: true,
            IsApipaAddress: false,
            Gateway: new GatewayCheckResult(true, 3, 3, 2, null),
            Dns: new DnsCheckResult([
                new DnsDomainResult("example.com", true, 20, 1, null),
                new DnsDomainResult("cloudflare.com", false, 3000, 0, "Timed out")
            ]),
            Internet: new InternetCheckResult(true, 19, false, null, null),
            Https: new HttpsCheckResult(true, 28, false, null));

        var outcome = _interpreter.Interpret(bundle);

        Assert.Equal(ConnectionOverallState.Unstable, outcome.OverallState);
        Assert.Single(outcome.Findings);
        Assert.Equal("finding-dns-partial", outcome.Findings[0].Id);
        Assert.Equal(DiagnosticConfidence.Low, outcome.Findings[0].Confidence);
    }

    [Fact]
    public void Tls_Error_Reports_LimitedConnection_With_Cert_Guidance()
    {
        var bundle = new DiagnosticEvidenceBundle(
            HealthySnapshot(),
            HasActiveAdapter: true,
            HasValidLocalIp: true,
            IsApipaAddress: false,
            Gateway: new GatewayCheckResult(true, 3, 3, 2, null),
            Dns: new DnsCheckResult([new DnsDomainResult("example.com", true, 15, 1, null)]),
            Internet: new InternetCheckResult(true, 20, false, null, null),
            Https: new HttpsCheckResult(false, null, TlsError: true, "Remote certificate invalid"));

        var outcome = _interpreter.Interpret(bundle);

        Assert.Equal(ConnectionOverallState.LimitedConnection, outcome.OverallState);
        Assert.Single(outcome.Findings);
        Assert.Equal("finding-https-failure", outcome.Findings[0].Id);
        Assert.Contains("certificate", outcome.Findings[0].Title, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Weak_Wifi_Signal_Reports_Unstable()
    {
        var bundle = new DiagnosticEvidenceBundle(
            HealthySnapshot(signal: 28),
            HasActiveAdapter: true,
            HasValidLocalIp: true,
            IsApipaAddress: false,
            Gateway: new GatewayCheckResult(true, 3, 3, 5, null),
            Dns: new DnsCheckResult([new DnsDomainResult("example.com", true, 18, 1, null)]),
            Internet: new InternetCheckResult(true, 22, false, null, null),
            Https: new HttpsCheckResult(true, 35, false, null));

        var outcome = _interpreter.Interpret(bundle);

        Assert.Equal(ConnectionOverallState.Unstable, outcome.OverallState);
        Assert.Single(outcome.Findings);
        Assert.Equal("finding-unstable-connection", outcome.Findings[0].Id);
    }

    [Fact]
    public void Apipa_Address_Reports_NoInternet_With_Dhcp_Action()
    {
        var snap = new NetworkSnapshot
        {
            AdapterName = "Ethernet",
            ConnectionType = "Ethernet",
            LocalIpAddress = "169.254.12.34",
            DefaultGateway = null,
            IsDhcpEnabled = true
        };

        var bundle = new DiagnosticEvidenceBundle(
            snap,
            HasActiveAdapter: true,
            HasValidLocalIp: false,
            IsApipaAddress: true,
            Gateway: null,
            Dns: null,
            Internet: null,
            Https: null);

        var outcome = _interpreter.Interpret(bundle);

        Assert.Equal(ConnectionOverallState.NoInternet, outcome.OverallState);
        Assert.Single(outcome.Findings);
        Assert.Equal("finding-local-ip", outcome.Findings[0].Id);
        Assert.Contains(outcome.Findings[0].Actions, a => a.Id == "action-renew-dhcp");
    }
}
