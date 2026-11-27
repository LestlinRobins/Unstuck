using Unstuck.Core.Models;

namespace Unstuck.Core.Diagnosis;

/// <summary>
/// Offline-testable, rules-based diagnosis interpreter that correlates multi-layer
/// network evidence into human-readable findings with calibrated confidence.
/// </summary>
public sealed class RulesBasedDiagnosisInterpreter : IDiagnosisInterpreter
{
    private const int WeakWifiThresholdPercent = 40;
    private const double HighLatencyThresholdMs = 150.0;

    public DiagnosisOutcome Interpret(DiagnosticEvidenceBundle e)
    {
        var findings = new List<Finding>();

        // 1. No active network adapter
        if (!e.HasActiveAdapter)
        {
            findings.Add(new Finding
            {
                Id = "finding-no-adapter",
                Title = "No active network connection",
                PlainLanguageExplanation = "Your computer does not appear to be connected to Wi-Fi or Ethernet.",
                LikelyCause = "Wi-Fi may be turned off, an Ethernet cable may be unplugged, or Airplane Mode is enabled.",
                Evidence = ["No operational Wi-Fi or Ethernet adapter with an active link was found."],
                Confidence = DiagnosticConfidence.High,
                RecommendedNextStep = "Turn on Wi-Fi and connect to a network, or check your Ethernet cable.",
                TechnicalExplanation = $"Adapter={e.Snapshot.AdapterName}, Type={e.Snapshot.ConnectionType}",
                Severity = DiagnosticStatus.Failed,
                Actions =
                [
                    new TroubleshootingAction
                    {
                        Id = "action-check-physical",
                        Title = "Verify Wi-Fi or Ethernet connection",
                        Description = "Open Windows Quick Settings and confirm Wi-Fi is enabled or your cable is seated.",
                        WhatItDoes = "Ensures the network adapter has an active physical or wireless link.",
                        Kind = TroubleshootingActionKind.UserInstruction,
                        IsReversible = true
                    }
                ]
            });

            return new DiagnosisOutcome(
                ConnectionOverallState.NoInternet,
                "Not connected to a network",
                "No active Wi-Fi or Ethernet connection was detected.",
                "This appears to be local to your PC—no active Wi-Fi or Ethernet link was found.",
                findings);
        }

        // 2. Invalid local IP / APIPA / Missing gateway
        if (!e.HasValidLocalIp)
        {
            findings.Add(new Finding
            {
                Id = "finding-local-ip",
                Title = e.IsApipaAddress
                    ? "Unable to get an IP address from your router"
                    : "Missing local network configuration",
                PlainLanguageExplanation = "Your device is connected to the network hardware, but it did not receive a valid local address or router address.",
                LikelyCause = e.IsApipaAddress
                    ? "Your router's DHCP server did not respond, so Windows assigned a temporary 169.254.x.x address."
                    : "Local IPv4 address or default gateway is missing.",
                Evidence =
                [
                    $"Local IPv4: {e.Snapshot.LocalIpAddress ?? "None"}",
                    $"Default Gateway: {e.Snapshot.DefaultGateway ?? "None"}"
                ],
                Confidence = DiagnosticConfidence.High,
                RecommendedNextStep = "Disconnect and reconnect to the network, or restart your router.",
                TechnicalExplanation = $"IPv4={e.Snapshot.LocalIpAddress ?? "None"}, Gateway={e.Snapshot.DefaultGateway ?? "None"}, DHCP={e.Snapshot.IsDhcpEnabled}",
                Severity = DiagnosticStatus.Failed,
                Actions =
                [
                    new TroubleshootingAction
                    {
                        Id = "action-renew-dhcp",
                        Title = "Renew your local IP address",
                        Description = "Asks your router for a fresh local IP configuration.",
                        WhatItDoes = "Releases and renews the DHCP lease on the active adapter.",
                        Kind = TroubleshootingActionKind.AppAction,
                        IsReversible = true,
                        RequiresConfirmation = true
                    }
                ]
            });

            return new DiagnosisOutcome(
                ConnectionOverallState.NoInternet,
                "Local network setup incomplete",
                "Your PC could not obtain a valid local network configuration.",
                "This appears to be local to your PC or router—Windows could not obtain a valid IP configuration.",
                findings);
        }

        // 3. Captive portal
        if (e.Internet?.CaptivePortalDetected == true)
        {
            findings.Add(new Finding
            {
                Id = "finding-captive-portal",
                Title = "Wi-Fi sign-in required",
                PlainLanguageExplanation = "You are connected to the network, but it is redirecting web traffic to a sign-in or terms page.",
                LikelyCause = "This Wi-Fi network uses a captive portal before granting full internet access.",
                Evidence =
                [
                    "HTTP connectivity probe was intercepted or redirected.",
                    $"Redirect target: {e.Internet.CaptivePortalLocation ?? "Portal page"}"
                ],
                Confidence = DiagnosticConfidence.High,
                RecommendedNextStep = "Open your web browser to complete the Wi-Fi sign-in page.",
                TechnicalExplanation = $"CaptivePortalLocation={e.Internet.CaptivePortalLocation ?? "Unexpected HTTP body"}",
                Severity = DiagnosticStatus.Warning,
                Actions =
                [
                    new TroubleshootingAction
                    {
                        Id = "action-open-portal",
                        Title = "Open sign-in page in browser",
                        Description = "Opens a standard HTTP check page so your browser displays the Wi-Fi login screen.",
                        WhatItDoes = "Launches your default browser to trigger the network's captive portal.",
                        Kind = TroubleshootingActionKind.UserInstruction,
                        IsReversible = true
                    }
                ]
            });

            return new DiagnosisOutcome(
                ConnectionOverallState.LimitedConnection,
                "Wi-Fi sign-in required",
                "This network is waiting for you to sign in or accept terms.",
                "Your PC and local Wi-Fi are working, but the network itself is holding traffic at a sign-in page.",
                findings);
        }

        // 4. Gateway unreachable AND direct external IP unreachable -> router/local link down
        if (e.Gateway is { Reachable: false } && e.Internet is { DirectIpReachable: false })
        {
            findings.Add(new Finding
            {
                Id = "finding-gateway-unreachable",
                Title = "Router is not responding",
                PlainLanguageExplanation = "Your PC cannot reach your local router or the internet.",
                LikelyCause = "Your router may be powered off, restarting, or unreachable on the local network.",
                Evidence =
                [
                    $"0 of {e.Gateway.Sent} gateway probes succeeded ({e.Snapshot.DefaultGateway}).",
                    "Direct external IP connectivity also failed."
                ],
                Confidence = DiagnosticConfidence.High,
                RecommendedNextStep = "Check that your router is powered on and restart it if needed.",
                TechnicalExplanation = e.Gateway.ErrorMessage ?? "Gateway ICMP timeout",
                Severity = DiagnosticStatus.Failed,
                Actions =
                [
                    new TroubleshootingAction
                    {
                        Id = "action-restart-router",
                        Title = "Restart your router",
                        Description = "Unplug your router for 30 seconds, then plug it back in and wait 1 minute.",
                        WhatItDoes = "Reboots your local router and re-establishes the ISP link.",
                        Kind = TroubleshootingActionKind.UserInstruction,
                        IsReversible = true
                    }
                ]
            });

            return new DiagnosisOutcome(
                ConnectionOverallState.NoInternet,
                "Your router is not responding",
                "Your PC is connected locally, but cannot reach your router or the internet.",
                "This appears to be on your local network or router—other devices on the same router are likely affected too.",
                findings);
        }

        // 5. Direct IP works, but ALL DNS lookups failed -> DNS issue
        if (e.Internet is { DirectIpReachable: true } && e.Dns is { AllFailed: true })
        {
            findings.Add(new Finding
            {
                Id = "finding-dns-failure",
                Title = "DNS server is not responding",
                PlainLanguageExplanation = "Your internet connection works at the IP level, but your PC cannot translate website names into addresses.",
                LikelyCause = "Your configured DNS server may be down, overloaded, or blocked.",
                Evidence =
                [
                    "Direct external IP connectivity succeeded.",
                    $"All {e.Dns.DomainResults.Count} independent DNS lookups failed."
                ],
                Confidence = DiagnosticConfidence.High,
                RecommendedNextStep = "Clear your local DNS cache or check your DNS server settings.",
                TechnicalExplanation = string.Join("; ", e.Dns.DomainResults.Select(d => $"{d.Domain}: {d.ErrorMessage}")),
                Severity = DiagnosticStatus.Failed,
                Actions =
                [
                    new TroubleshootingAction
                    {
                        Id = "action-flush-dns",
                        Title = "Clear local DNS cache",
                        Description = "Removes stale address records stored on this PC.",
                        WhatItDoes = "Flushes the Windows DNS client resolver cache without altering your network configuration.",
                        Kind = TroubleshootingActionKind.AppAction,
                        IsReversible = true,
                        RequiresConfirmation = true
                    }
                ]
            });

            return new DiagnosisOutcome(
                ConnectionOverallState.LimitedConnection,
                "We found a DNS problem",
                "Your PC can reach the internet, but it cannot translate website names.",
                "Your internet connection is reaching external servers, but DNS lookup on this PC or your router is failing.",
                findings);
        }

        // 6. Gateway reachable, but direct external IP unreachable -> ISP / WAN / Firewall / VPN
        if (e.Gateway is { Reachable: true } && e.Internet is { DirectIpReachable: false })
        {
            findings.Add(new Finding
            {
                Id = "finding-wan-unreachable",
                Title = "No internet access beyond your router",
                PlainLanguageExplanation = "Your PC can communicate with your router, but traffic is not reaching the wider internet.",
                LikelyCause = "Your ISP or modem connection may be down, or a VPN/firewall is blocking outbound traffic.",
                Evidence =
                [
                    $"Router ({e.Snapshot.DefaultGateway}) responded in {e.Gateway.AverageLatencyMs:F0} ms.",
                    "Direct external IP connectivity checks failed."
                ],
                Confidence = DiagnosticConfidence.Medium,
                RecommendedNextStep = "Check your modem's internet light, or temporarily disconnect any VPN to test.",
                TechnicalExplanation = e.Internet.ErrorMessage ?? "External TCP/443 reachability failed",
                Severity = DiagnosticStatus.Failed,
                Actions =
                [
                    new TroubleshootingAction
                    {
                        Id = "action-check-modem-vpn",
                        Title = "Check modem and VPN status",
                        Description = "Verify your modem shows an online link and test with any VPN disconnected.",
                        WhatItDoes = "Helps isolate whether the block is on your PC or with your ISP.",
                        Kind = TroubleshootingActionKind.UserInstruction,
                        IsReversible = true
                    }
                ]
            });

            return new DiagnosisOutcome(
                ConnectionOverallState.NoInternet,
                "No internet access",
                "Your PC reaches your router, but traffic is not reaching the internet.",
                "Your local network looks healthy, but multiple external checks are failing—your ISP or an upstream connection may be experiencing a problem.",
                findings);
        }

        // 7. HTTPS / TLS failures when DNS + IP succeeded
        if (e.Https is { Succeeded: false })
        {
            findings.Add(new Finding
            {
                Id = "finding-https-failure",
                Title = e.Https.TlsError
                    ? "Secure HTTPS certificate or TLS error"
                    : "Secure HTTPS connections are failing",
                PlainLanguageExplanation = "Basic internet connectivity works, but encrypted web requests (HTTPS) could not complete.",
                LikelyCause = e.Https.TlsError
                    ? "Your system clock may be incorrect, or a proxy/antivirus is intercepting HTTPS certificates."
                    : "A proxy, VPN, or firewall may be blocking HTTPS traffic.",
                Evidence = [$"HTTPS check failed: {e.Https.ErrorMessage ?? "Unknown error"}"],
                Confidence = DiagnosticConfidence.Medium,
                RecommendedNextStep = e.Https.TlsError
                    ? "Check that your Windows date and time are accurate, and review any proxy or security software."
                    : "Check any active VPN or Windows proxy settings.",
                TechnicalExplanation = $"TlsError={e.Https.TlsError}, Error={e.Https.ErrorMessage}",
                Severity = DiagnosticStatus.Failed
            });

            return new DiagnosisOutcome(
                ConnectionOverallState.LimitedConnection,
                "Secure web connections are failing",
                "Basic connectivity works, but encrypted HTTPS requests could not complete.",
                "Your network is reaching the internet, but something on this PC (such as clock, proxy, VPN, or antivirus) is interfering with HTTPS.",
                findings);
        }

        // 8. Partial DNS failure (some domains succeeded, some failed) -> don't overclaim
        if (e.Dns is { AnySucceeded: true } && e.Dns.SucceededCount < e.Dns.DomainResults.Count)
        {
            findings.Add(new Finding
            {
                Id = "finding-dns-partial",
                Title = "Intermittent DNS lookup failures",
                PlainLanguageExplanation = "Some website names resolved, while others failed. Your DNS server may be slow or dropping occasional requests.",
                LikelyCause = "Temporary DNS congestion or an unstable upstream resolver.",
                Evidence = e.Dns.DomainResults
                    .Select(d => $"{d.Domain}: {(d.Succeeded ? $"OK ({d.DurationMs:F0} ms)" : d.ErrorMessage ?? "Failed")}")
                    .ToList(),
                Confidence = DiagnosticConfidence.Low,
                RecommendedNextStep = "Wait a moment and run the check again to see if the issue persists.",
                TechnicalExplanation = $"Succeeded={e.Dns.SucceededCount}/{e.Dns.DomainResults.Count}",
                Severity = DiagnosticStatus.Warning
            });

            return new DiagnosisOutcome(
                ConnectionOverallState.Unstable,
                "Your DNS lookup is inconsistent",
                "Some website names resolved while others failed.",
                "Your internet is reachable, but DNS lookups are inconsistent—this may be your DNS server or a specific domain.",
                findings);
        }

        // 9. Stability / weak Wi-Fi / high latency / packet loss / jitter warnings
        var isWeakWifi = e.Snapshot.SignalQualityPercent is int sig && sig < WeakWifiThresholdPercent;
        var hasGatewayLoss = e.Gateway is { Reachable: true } && e.Gateway.Received < e.Gateway.Sent;
        var hasExternalLoss = e.Stability is { PacketLossPercent: > 10.0 };
        var hasHighJitter = e.Stability?.JitterMs is > 50.0;
        var isHighLatency = (e.Internet?.DirectIpLatencyMs ?? 0) > HighLatencyThresholdMs
                            || (e.Https?.LatencyMs ?? 0) > HighLatencyThresholdMs
                            || (e.Stability?.AverageLatencyMs ?? 0) > HighLatencyThresholdMs;

        if (isWeakWifi || hasGatewayLoss || hasExternalLoss || hasHighJitter || isHighLatency)
        {
            var evidenceList = new List<string>();
            if (isWeakWifi) evidenceList.Add($"Wi-Fi signal quality is low ({e.Snapshot.SignalQualityPercent}%).");
            if (hasGatewayLoss) evidenceList.Add($"Local router packet loss detected ({e.Gateway!.Received}/{e.Gateway.Sent} replies).");
            if (hasExternalLoss) evidenceList.Add($"External packet loss detected ({e.Stability!.PacketLossPercent:F0}% across {e.Stability.Sent} probes to {e.Stability.TargetHost}).");
            if (hasHighJitter) evidenceList.Add($"High latency variation (jitter {e.Stability!.JitterMs:F0} ms).");
            if (isHighLatency) evidenceList.Add($"Elevated latency observed ({Math.Max(e.Internet?.DirectIpLatencyMs ?? 0, e.Stability?.AverageLatencyMs ?? 0):F0} ms).");

            findings.Add(new Finding
            {
                Id = "finding-unstable-connection",
                Title = "Connection works, but shows signs of instability",
                PlainLanguageExplanation = "You can reach the internet, but weak Wi-Fi signal, packet loss, or high latency may cause slowdowns or drops.",
                LikelyCause = isWeakWifi ? "Distance or interference between your PC and Wi-Fi router." : "Network congestion or local wireless interference.",
                Evidence = evidenceList,
                Confidence = DiagnosticConfidence.Medium,
                RecommendedNextStep = isWeakWifi
                    ? "Move closer to your router or switch to Ethernet if possible."
                    : "Check for heavy downloads on your network or restart your router if slowdowns continue.",
                TechnicalExplanation = string.Join(" | ", evidenceList),
                Severity = DiagnosticStatus.Warning
            });

            return new DiagnosisOutcome(
                ConnectionOverallState.Unstable,
                "Your connection is unstable",
                "Internet access is working, but signal quality or latency may affect performance.",
                "You can reach external services, but local Wi-Fi signal or line stability is degraded.",
                findings);
        }

        // 10. All checks healthy (Note: even if gateway ICMP was blocked, if IP + DNS + HTTPS all succeeded, connection is healthy!)
        return new DiagnosisOutcome(
            ConnectionOverallState.Connected,
            "Your connection looks healthy",
            "All the connectivity checks we performed passed. If you're still experiencing a problem, it may be specific to an application, website, or service.",
            "It's likely not your internet—your PC, router, DNS, and external services all responded normally.",
            findings);
    }
}
