using Unstuck.Core.Models;
using Unstuck.Core.Reporting;
using Unstuck.Core.Storage;
using Xunit;

namespace Unstuck.Tests;

public class Phase6ReportingAndStorageTests
{
    private static DiagnosticSession SampleSession() => new()
    {
        SessionId = Guid.NewGuid(),
        StartedAt = DateTimeOffset.Now,
        CompletedAt = DateTimeOffset.Now.AddSeconds(2),
        OverallState = ConnectionOverallState.LimitedConnection,
        Headline = "We found a DNS problem",
        Subheadline = "Your PC can reach the internet, but it cannot translate website names.",
        IsSimulated = false,
        Snapshot = new NetworkSnapshot
        {
            AdapterName = "Intel(R) Wi-Fi 6E AX211",
            ConnectionType = "Wi-Fi",
            Ssid = "MyPrivateHomeWiFi",
            LocalIpAddress = "192.168.1.42",
            DefaultGateway = "192.168.1.1",
            DnsServers = ["192.168.1.1"]
        },
        Results =
        [
            new DiagnosticResult
            {
                DiagnosticId = "step-dns",
                Name = "DNS Resolution",
                Layer = ConnectionLayer.Dns,
                Status = DiagnosticStatus.Failed,
                Summary = "DNS timed out against 192.168.1.1",
                TechnicalDetails = "Query to 192.168.1.1 timed out"
            }
        ],
        Findings =
        [
            new Finding
            {
                Id = "finding-dns-failure",
                Title = "DNS server is not responding",
                PlainLanguageExplanation = "Connected to MyPrivateHomeWiFi at 192.168.1.42, but DNS failed.",
                LikelyCause = "DNS server 192.168.1.1 is unreachable.",
                RecommendedNextStep = "Clear your DNS cache."
            }
        ]
    };

    [Fact]
    public void ReportGenerator_Redacts_Ips_Ssid_And_Adapter_When_Enabled()
    {
        var generator = new DiagnosticReportGenerator();
        var md = generator.FormatMarkdown(SampleSession(), redactSensitiveInfo: true);
        var json = generator.FormatJson(SampleSession(), redactSensitiveInfo: true);

        Assert.DoesNotContain("192.168.1.42", md);
        Assert.DoesNotContain("192.168.1.1", md);
        Assert.DoesNotContain("MyPrivateHomeWiFi", md);
        Assert.DoesNotContain("Intel(R) Wi-Fi 6E AX211", md);
        Assert.Contains("[REDACTED_IP]", md);
        Assert.Contains("[REDACTED_SSID]", md);

        Assert.DoesNotContain("192.168.1.42", json);
        Assert.DoesNotContain("MyPrivateHomeWiFi", json);
    }

    [Fact]
    public void ReportGenerator_Preserves_Details_When_Redaction_Disabled()
    {
        var generator = new DiagnosticReportGenerator();
        var md = generator.FormatMarkdown(SampleSession(), redactSensitiveInfo: false);

        Assert.Contains("192.168.1.42", md);
        Assert.Contains("MyPrivateHomeWiFi", md);
        Assert.Contains("Intel(R) Wi-Fi 6E AX211", md);
    }

    [Fact]
    public void JsonHistoryService_Persists_And_Clears_Sessions()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"unstuck-test-{Guid.NewGuid():N}");
        try
        {
            var store1 = new JsonHistoryService(tempDir, retentionDays: 30);
            store1.AddSession(SampleSession());
            Assert.Single(store1.GetSessions());

            // Reload from disk in a fresh instance
            var store2 = new JsonHistoryService(tempDir, retentionDays: 30);
            Assert.Single(store2.GetSessions());

            store2.Clear();
            Assert.Empty(store2.GetSessions());
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
