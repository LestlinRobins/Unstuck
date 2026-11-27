using Unstuck.Core.Engine;
using Unstuck.Core.Interfaces;
using Unstuck.Core.Models;
using Xunit;

namespace Unstuck.Tests;

public class ConnectivityDiagnosticEngineTests
{
    private static NetworkSnapshot ValidWifiSnapshot() => new()
    {
        AdapterName = "Test Wi-Fi",
        ConnectionType = "Wi-Fi",
        Ssid = "TestNet",
        SignalQualityPercent = 85,
        LocalIpAddress = "192.168.1.50",
        SubnetMask = "255.255.255.0",
        DefaultGateway = "192.168.1.1",
        DnsServers = ["192.168.1.1"],
        IsDhcpEnabled = true,
        IsSimulated = false
    };

    [Fact]
    public async Task Engine_Detects_Disconnected_Adapter_And_Skips_Downstream()
    {
        var engine = new ConnectivityDiagnosticEngine(
            new FakeAdapterProbe(new NetworkSnapshot { AdapterName = "None", ConnectionType = "Disconnected" }),
            new FakeGatewayProbe(new GatewayCheckResult(false, 3, 0, null, "N/A")),
            new FakeDnsProbe(new DnsCheckResult([])),
            new FakeInternetProbe(new InternetCheckResult(false, null, false, null, "N/A")),
            new FakeHttpsProbe(new HttpsCheckResult(false, null, false, "N/A")));

        var session = await engine.RunDiagnosticsAsync();

        Assert.False(session.IsSimulated);
        Assert.Equal(ConnectionOverallState.NoInternet, session.OverallState);
        Assert.Equal(DiagnosticStatus.Failed, session.Results[0].Status);
        Assert.All(session.Results.Skip(1), r => Assert.Equal(DiagnosticStatus.Skipped, r.Status));
        Assert.Single(session.Findings);
        Assert.Equal("finding-no-adapter", session.Findings[0].Id);
    }

    [Fact]
    public async Task Engine_Detects_Dns_Failure_When_Direct_Ip_Succeeds()
    {
        var engine = new ConnectivityDiagnosticEngine(
            new FakeAdapterProbe(ValidWifiSnapshot()),
            new FakeGatewayProbe(new GatewayCheckResult(true, 3, 3, 2.0, null)),
            new FakeDnsProbe(new DnsCheckResult([
                new DnsDomainResult("example.com", false, 3000, 0, "Timed out"),
                new DnsDomainResult("cloudflare.com", false, 3000, 0, "Timed out")
            ])),
            new FakeInternetProbe(new InternetCheckResult(true, 18.5, false, null, null)),
            new FakeHttpsProbe(new HttpsCheckResult(true, 25.0, false, null)));

        var session = await engine.RunDiagnosticsAsync();

        Assert.Equal(ConnectionOverallState.LimitedConnection, session.OverallState);
        Assert.Single(session.Findings);
        Assert.Equal("finding-dns-failure", session.Findings[0].Id);
        Assert.Equal(DiagnosticConfidence.High, session.Findings[0].Confidence);
    }

    [Fact]
    public async Task Engine_Detects_Captive_Portal()
    {
        var engine = new ConnectivityDiagnosticEngine(
            new FakeAdapterProbe(ValidWifiSnapshot()),
            new FakeGatewayProbe(new GatewayCheckResult(true, 3, 3, 4.0, null)),
            new FakeDnsProbe(new DnsCheckResult([new DnsDomainResult("example.com", true, 12, 1, null)])),
            new FakeInternetProbe(new InternetCheckResult(true, 15.0, true, "http://login.wifi.local", null)),
            new FakeHttpsProbe(new HttpsCheckResult(false, null, false, "Blocked")));

        var session = await engine.RunDiagnosticsAsync();

        Assert.Equal(ConnectionOverallState.LimitedConnection, session.OverallState);
        Assert.Single(session.Findings);
        Assert.Equal("finding-captive-portal", session.Findings[0].Id);
    }

    [Fact]
    public async Task Engine_Reports_Connected_When_All_Layers_Pass()
    {
        var engine = new ConnectivityDiagnosticEngine(
            new FakeAdapterProbe(ValidWifiSnapshot()),
            new FakeGatewayProbe(new GatewayCheckResult(true, 3, 3, 2.1, null)),
            new FakeDnsProbe(new DnsCheckResult([
                new DnsDomainResult("example.com", true, 15, 1, null),
                new DnsDomainResult("cloudflare.com", true, 14, 1, null)
            ])),
            new FakeInternetProbe(new InternetCheckResult(true, 19.0, false, null, null)),
            new FakeHttpsProbe(new HttpsCheckResult(true, 32.0, false, null)));

        var session = await engine.RunDiagnosticsAsync();

        Assert.Equal(ConnectionOverallState.Connected, session.OverallState);
        Assert.Empty(session.Findings);
        Assert.All(session.Results, r => Assert.Equal(DiagnosticStatus.Passed, r.Status));
    }

    private sealed class FakeAdapterProbe(NetworkSnapshot snapshot) : IAdapterProbe
    {
        public Task<NetworkSnapshot> InspectActiveAdapterAsync(CancellationToken ct = default) => Task.FromResult(snapshot);
    }

    private sealed class FakeGatewayProbe(GatewayCheckResult result) : IGatewayProbe
    {
        public Task<GatewayCheckResult> CheckGatewayAsync(string ip, TimeSpan t, CancellationToken ct = default) => Task.FromResult(result);
    }

    private sealed class FakeDnsProbe(DnsCheckResult result) : IDnsProbe
    {
        public Task<DnsCheckResult> CheckDnsAsync(IReadOnlyList<string> d, TimeSpan t, CancellationToken ct = default) => Task.FromResult(result);
    }

    private sealed class FakeInternetProbe(InternetCheckResult result) : IInternetProbe
    {
        public Task<InternetCheckResult> CheckInternetAsync(TimeSpan t, CancellationToken ct = default) => Task.FromResult(result);
    }

    private sealed class FakeHttpsProbe(HttpsCheckResult result) : IHttpsProbe
    {
        public Task<HttpsCheckResult> CheckHttpsAsync(TimeSpan t, CancellationToken ct = default) => Task.FromResult(result);
    }
}
