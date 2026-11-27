using Unstuck.Core.Interfaces;
using Unstuck.Core.Models;

namespace Unstuck.Core.Mocks;

/// <summary>
/// Provides explicitly labeled simulated diagnostic runs and snapshots for Phase 1 UI development and offline testing.
/// </summary>
public sealed class MockDiagnosticEngine : IDiagnosticEngine
{
    public bool IsSimulated => true;

    public Task<NetworkSnapshot> GetCurrentSnapshotAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(CreateSnapshot(SimulatedScenario.DnsFailure));
    }

    public async Task<DiagnosticSession> RunDiagnosticsAsync(
        SimulatedScenario? scenario = null,
        IProgress<DiagnosticProgressUpdate>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var activeScenario = scenario ?? SimulatedScenario.DnsFailure;
        var startedAt = DateTimeOffset.Now;
        var snapshot = CreateSnapshot(activeScenario);
        var plan = BuildPlan(activeScenario);
        var results = new List<DiagnosticResult>(plan.Count);

        for (var i = 0; i < plan.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var step = plan[i];

            progress?.Report(new DiagnosticProgressUpdate(
                i + 1,
                plan.Count,
                step.Name,
                step.Layer,
                DiagnosticStatus.Running,
                $"Checking {step.Name.ToLowerInvariant()}..."));

            await Task.Delay(step.SimulatedDelayMs, cancellationToken);

            var stepStart = DateTimeOffset.Now - TimeSpan.FromMilliseconds(step.SimulatedDelayMs);
            var result = new DiagnosticResult
            {
                DiagnosticId = step.Id,
                Name = step.Name,
                Layer = step.Layer,
                Status = step.Status,
                StartedAt = stepStart,
                CompletedAt = DateTimeOffset.Now,
                Summary = step.Summary,
                Details = step.Details,
                TechnicalDetails = step.TechnicalDetails,
                FailureReason = step.FailureReason,
                Confidence = step.Confidence,
                Evidence = step.Evidence,
                SuggestedActions = step.Actions
            };

            results.Add(result);

            progress?.Report(new DiagnosticProgressUpdate(
                i + 1,
                plan.Count,
                step.Name,
                step.Layer,
                step.Status,
                step.Summary,
                result));
        }

        var (overallState, headline, subheadline, findings) = BuildOutcome(activeScenario);

        return new DiagnosticSession
        {
            SessionId = Guid.NewGuid(),
            StartedAt = startedAt,
            CompletedAt = DateTimeOffset.Now,
            OverallState = overallState,
            Headline = headline,
            Subheadline = subheadline,
            IsSimulated = true,
            ScenarioLabel = activeScenario.ToString(),
            Snapshot = snapshot,
            Results = results,
            Findings = findings
        };
    }

    private static NetworkSnapshot CreateSnapshot(SimulatedScenario scenario) => scenario switch
    {
        SimulatedScenario.GatewayUnreachable => new NetworkSnapshot
        {
            AdapterName = "Intel(R) Wi-Fi 6E AX211 160MHz",
            ConnectionType = "Wi-Fi",
            Ssid = "HomeNetwork-5G",
            SignalQualityPercent = 82,
            Band = "5 GHz",
            LocalIpAddress = "192.168.1.42",
            SubnetMask = "255.255.255.0",
            DefaultGateway = "192.168.1.1",
            DnsServers = ["192.168.1.1"],
            IsDhcpEnabled = true,
            LinkSpeedMbps = 866,
            IsSimulated = true
        },
        SimulatedScenario.UnstableWifi => new NetworkSnapshot
        {
            AdapterName = "Intel(R) Wi-Fi 6E AX211 160MHz",
            ConnectionType = "Wi-Fi",
            Ssid = "Studio-Mesh",
            SignalQualityPercent = 34,
            Band = "2.4 GHz",
            LocalIpAddress = "192.168.50.118",
            SubnetMask = "255.255.255.0",
            DefaultGateway = "192.168.50.1",
            DnsServers = ["1.1.1.1", "8.8.8.8"],
            IsDhcpEnabled = true,
            LinkSpeedMbps = 72,
            IsSimulated = true
        },
        SimulatedScenario.CaptivePortal => new NetworkSnapshot
        {
            AdapterName = "Intel(R) Wi-Fi 6E AX211 160MHz",
            ConnectionType = "Wi-Fi",
            Ssid = "Airport_Free_WiFi",
            SignalQualityPercent = 76,
            Band = "5 GHz",
            LocalIpAddress = "172.16.40.91",
            SubnetMask = "255.255.240.0",
            DefaultGateway = "172.16.32.1",
            DnsServers = ["172.16.32.1"],
            IsDhcpEnabled = true,
            LinkSpeedMbps = 433,
            IsSimulated = true
        },
        _ => new NetworkSnapshot
        {
            AdapterName = "Intel(R) Wi-Fi 6E AX211 160MHz",
            ConnectionType = "Wi-Fi",
            Ssid = "HomeNetwork-5G",
            SignalQualityPercent = 88,
            Band = "5 GHz",
            LocalIpAddress = "192.168.1.42",
            SubnetMask = "255.255.255.0",
            DefaultGateway = "192.168.1.1",
            DnsServers = ["192.168.1.1"],
            IsDhcpEnabled = true,
            Ipv6Address = "fe80::4a2b:91c4:12d0:7f11",
            LinkSpeedMbps = 1200,
            IsSimulated = true
        }
    };

    private static (ConnectionOverallState State, string Headline, string Subheadline, IReadOnlyList<Finding> Findings) BuildOutcome(SimulatedScenario scenario)
    {
        return scenario switch
        {
            SimulatedScenario.Healthy => (
                ConnectionOverallState.Connected,
                "Everything looks good",
                "Your computer is connected to Wi-Fi and reaching the internet normally.",
                []),

            SimulatedScenario.DnsFailure => (
                ConnectionOverallState.LimitedConnection,
                "We found a problem with website name lookup",
                "Your computer is connected to Wi-Fi and can reach the internet, but it cannot translate website names (DNS).",
                [
                    new Finding
                    {
                        Id = "finding-dns-unresponsive",
                        Title = "DNS server is not responding",
                        PlainLanguageExplanation = "Your device can talk to your router and reach external IP addresses, but requests to look up website names like example.com are timing out.",
                        LikelyCause = "Your configured DNS server (192.168.1.1) may be overloaded or not forwarding queries.",
                        Evidence =
                        [
                            "Local Wi-Fi adapter is connected with 88% signal.",
                            "Default gateway (192.168.1.1) responded in 2 ms.",
                            "Direct external IP connectivity check succeeded.",
                            "DNS resolution timed out across multiple independent domains."
                        ],
                        Confidence = DiagnosticConfidence.High,
                        RecommendedNextStep = "Flush your local DNS cache or test switching to a reliable DNS resolver.",
                        TechnicalExplanation = "UDP/53 and TCP/53 queries to 192.168.1.1 timed out after 3000 ms for 3 distinct A/AAAA records while direct IPv4 reachability to 1.1.1.1:443 succeeded.",
                        Severity = DiagnosticStatus.Failed,
                        Actions =
                        [
                            new TroubleshootingAction
                            {
                                Id = "action-flush-dns",
                                Title = "Clear local DNS cache",
                                Description = "Removes stale or corrupted address records stored on this PC.",
                                WhatItDoes = "Runs the Windows DNS client cache flush without changing any network settings.",
                                Kind = TroubleshootingActionKind.AppAction,
                                IsReversible = true,
                                RequiresConfirmation = true
                            },
                            new TroubleshootingAction
                            {
                                Id = "action-restart-router",
                                Title = "Restart your router",
                                Description = "Unplug your router for 30 seconds, then plug it back in.",
                                WhatItDoes = "Refreshes your router's built-in DNS forwarder and ISP session.",
                                Kind = TroubleshootingActionKind.UserInstruction,
                                IsReversible = true,
                                RequiresConfirmation = false
                            }
                        ]
                    }
                ]),

            SimulatedScenario.GatewayUnreachable => (
                ConnectionOverallState.NoInternet,
                "Your router is not responding",
                "Your PC is connected to Wi-Fi, but it cannot reach your local router or gateway.",
                [
                    new Finding
                    {
                        Id = "finding-gateway-unreachable",
                        Title = "Default gateway unreachable",
                        PlainLanguageExplanation = "Your device has a local IP address, but packets sent to your router (192.168.1.1) are not getting a reply.",
                        LikelyCause = "Your router may be frozen, restarting, or blocking local traffic.",
                        Evidence =
                        [
                            "Wi-Fi adapter is associated with HomeNetwork-5G.",
                            "Local IPv4 address 192.168.1.42 is assigned.",
                            "Gateway 192.168.1.1 failed 4 of 4 ICMP echo requests."
                        ],
                        Confidence = DiagnosticConfidence.High,
                        RecommendedNextStep = "Check that your router is powered on and restart it if needed.",
                        TechnicalExplanation = "ICMP echo to default gateway 192.168.1.1 timed out (100% loss). External tests were skipped because local gateway is unreachable.",
                        Severity = DiagnosticStatus.Failed,
                        Actions =
                        [
                            new TroubleshootingAction
                            {
                                Id = "action-check-router-power",
                                Title = "Restart your router",
                                Description = "Power cycle your router and wait 60 seconds for it to reconnect.",
                                WhatItDoes = "Restores router responsiveness if the device has stalled.",
                                Kind = TroubleshootingActionKind.UserInstruction,
                                IsReversible = true,
                                RequiresConfirmation = false
                            }
                        ]
                    }
                ]),

            SimulatedScenario.CaptivePortal => (
                ConnectionOverallState.LimitedConnection,
                "Wi-Fi sign-in required",
                "You are connected to Airport_Free_WiFi, but the network is redirecting traffic to a login page.",
                [
                    new Finding
                    {
                        Id = "finding-captive-portal",
                        Title = "Captive portal detected",
                        PlainLanguageExplanation = "Public Wi-Fi networks often require you to accept terms or sign in before allowing normal internet access.",
                        LikelyCause = "The network intercepted the connectivity check and returned a redirect.",
                        Evidence =
                        [
                            "Connected to Airport_Free_WiFi (76% signal).",
                            "Gateway 172.16.32.1 is reachable.",
                            "HTTP connectivity probe received an unexpected redirect (HTTP 302)."
                        ],
                        Confidence = DiagnosticConfidence.High,
                        RecommendedNextStep = "Open your browser to complete the Wi-Fi sign-in page.",
                        TechnicalExplanation = "Captive portal probe returned HTTP 302 instead of expected 204/200 response; TLS handshakes are blocked until portal authentication completes.",
                        Severity = DiagnosticStatus.Warning,
                        Actions =
                        [
                            new TroubleshootingAction
                            {
                                Id = "action-open-portal",
                                Title = "Open network sign-in page",
                                Description = "Opens the Wi-Fi login prompt in your default browser.",
                                WhatItDoes = "Navigates to the network's captive portal detection URL.",
                                Kind = TroubleshootingActionKind.UserInstruction,
                                IsReversible = true,
                                RequiresConfirmation = false
                            }
                        ]
                    }
                ]),

            SimulatedScenario.UnstableWifi => (
                ConnectionOverallState.Unstable,
                "Your connection is unstable",
                "Internet access is working, but high latency and packet loss on Wi-Fi may cause drops or buffering.",
                [
                    new Finding
                    {
                        Id = "finding-unstable-wifi",
                        Title = "Weak Wi-Fi signal and packet loss",
                        PlainLanguageExplanation = "Your Wi-Fi signal is weak (34%) on 2.4 GHz, and some test packets were lost.",
                        LikelyCause = "Distance, walls, or interference on the 2.4 GHz band.",
                        Evidence =
                        [
                            "Wi-Fi signal quality is 34% on 2.4 GHz.",
                            "Average latency to test target is 148 ms (jitter 62 ms).",
                            "20% packet loss observed across 10 sample probes."
                        ],
                        Confidence = DiagnosticConfidence.Medium,
                        RecommendedNextStep = "Move closer to your router or switch to a 5 GHz Wi-Fi network if available.",
                        TechnicalExplanation = "RSSI/LinkQuality 34% at 72 Mbps PHY rate; 2/10 ICMP probes lost, RTT min/avg/max = 38/148/290 ms.",
                        Severity = DiagnosticStatus.Warning,
                        Actions =
                        [
                            new TroubleshootingAction
                            {
                                Id = "action-move-closer",
                                Title = "Improve Wi-Fi signal",
                                Description = "Move closer to the router or use an Ethernet cable for stability.",
                                WhatItDoes = "Reduces wireless interference and retransmissions.",
                                Kind = TroubleshootingActionKind.Informational,
                                IsReversible = true,
                                RequiresConfirmation = false
                            }
                        ]
                    }
                ]),

            _ => (
                ConnectionOverallState.UnableToDetermine,
                "Unable to determine connection status",
                "Some diagnostic checks were inconclusive.",
                [])
        };
    }

    private sealed record StepSpec(
        string Id,
        string Name,
        ConnectionLayer Layer,
        DiagnosticStatus Status,
        int SimulatedDelayMs,
        string Summary,
        string Details,
        string TechnicalDetails,
        string? FailureReason,
        DiagnosticConfidence Confidence,
        IReadOnlyList<string> Evidence,
        IReadOnlyList<TroubleshootingAction> Actions);

    private static List<StepSpec> BuildPlan(SimulatedScenario scenario)
    {
        var isGatewayFail = scenario == SimulatedScenario.GatewayUnreachable;
        var isDnsFail = scenario == SimulatedScenario.DnsFailure;
        var isPortal = scenario == SimulatedScenario.CaptivePortal;
        var isUnstable = scenario == SimulatedScenario.UnstableWifi;

        return
        [
            new StepSpec(
                "step-adapter",
                "Network Adapter",
                ConnectionLayer.Device,
                DiagnosticStatus.Passed,
                320,
                "Active Wi-Fi adapter detected",
                "Intel(R) Wi-Fi 6E AX211 is enabled and connected.",
                "OperationalStatus=Up, InterfaceType=Wireless80211, Speed=1200Mbps",
                null,
                DiagnosticConfidence.High,
                ["Adapter is enabled and reporting link up."],
                []),

            new StepSpec(
                "step-local",
                "Local Network",
                ConnectionLayer.LocalNetwork,
                DiagnosticStatus.Passed,
                280,
                "Valid local IP configuration",
                "Your PC received a valid local IP address and gateway from DHCP.",
                "IPv4=192.168.1.42/24, DHCP=Enabled, Gateway=192.168.1.1",
                null,
                DiagnosticConfidence.High,
                ["Valid RFC1918 IPv4 address assigned via DHCP."],
                []),

            new StepSpec(
                "step-gateway",
                "Router / Gateway",
                ConnectionLayer.Gateway,
                isGatewayFail ? DiagnosticStatus.Failed : DiagnosticStatus.Passed,
                420,
                isGatewayFail ? "Router did not respond to reachability checks" : "Router is reachable (2 ms)",
                isGatewayFail ? "Packets sent to your local router timed out." : "Your computer can communicate with your local router.",
                isGatewayFail ? "ICMP 192.168.1.1: 4/4 timed out" : "ICMP 192.168.1.1: 4/4 replies, avg 2 ms",
                isGatewayFail ? "Gateway unreachable" : null,
                DiagnosticConfidence.High,
                [isGatewayFail ? "100% packet loss to default gateway." : "Gateway responded consistently."],
                []),

            new StepSpec(
                "step-dns",
                "DNS Resolution",
                ConnectionLayer.Dns,
                isGatewayFail ? DiagnosticStatus.Skipped : isDnsFail ? DiagnosticStatus.Failed : DiagnosticStatus.Passed,
                isGatewayFail ? 150 : 480,
                isGatewayFail ? "Skipped because router is unreachable" : isDnsFail ? "Website name lookup (DNS) failed" : "DNS resolution is working",
                isGatewayFail ? "Cannot test DNS until local router is reachable." : isDnsFail ? "Multiple domain lookups timed out." : "Resolved diagnostic domains in 18 ms.",
                isGatewayFail ? "Skipped" : isDnsFail ? "Query to 192.168.1.1 timed out after 3000 ms" : "Resolved 3/3 test domains via 192.168.1.1",
                isDnsFail ? "DNS server timeout" : null,
                DiagnosticConfidence.High,
                [isDnsFail ? "3 independent domain lookups failed." : "All tested domains resolved."],
                []),

            new StepSpec(
                "step-internet",
                "Internet Connectivity",
                ConnectionLayer.Internet,
                isGatewayFail ? DiagnosticStatus.Skipped : isPortal ? DiagnosticStatus.Warning : DiagnosticStatus.Passed,
                isGatewayFail ? 150 : 450,
                isGatewayFail ? "Skipped because router is unreachable" : isPortal ? "Captive portal sign-in detected" : "External internet is reachable",
                isGatewayFail ? "Cannot reach external hosts without a working gateway." : isPortal ? "Network redirected connectivity probe to a login page." : "Reached external connectivity endpoints.",
                isGatewayFail ? "Skipped" : isPortal ? "HTTP 302 redirect intercepted" : "TCP/443 reachability to 1.1.1.1 succeeded (21 ms)",
                isPortal ? "Captive portal intercept" : null,
                DiagnosticConfidence.High,
                [isPortal ? "HTTP probe returned redirect." : "Direct external IP check succeeded."],
                []),

            new StepSpec(
                "step-https",
                "HTTPS & Stability",
                ConnectionLayer.Https,
                isGatewayFail || isDnsFail || isPortal ? DiagnosticStatus.Skipped : isUnstable ? DiagnosticStatus.Warning : DiagnosticStatus.Passed,
                isGatewayFail || isDnsFail || isPortal ? 150 : 520,
                isGatewayFail || isDnsFail || isPortal ? "Skipped due to earlier failure" : isUnstable ? "High latency & 20% packet loss detected" : "HTTPS & stability look healthy",
                isUnstable ? "Latency averaged 148 ms with 20% packet loss." : "TLS handshake succeeded with low, steady latency.",
                isUnstable ? "RTT avg=148 ms, jitter=62 ms, loss=20%" : "TLS 1.3 handshake OK, RTT avg=22 ms, loss=0%",
                isUnstable ? "Elevated packet loss" : null,
                isUnstable ? DiagnosticConfidence.Medium : DiagnosticConfidence.High,
                [isUnstable ? "2 of 10 probes lost." : "0% packet loss across sample probes."],
                [])
        ];
    }
}
