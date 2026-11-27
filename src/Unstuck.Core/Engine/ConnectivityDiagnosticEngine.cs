using Unstuck.Core.Diagnosis;
using Unstuck.Core.Interfaces;
using Unstuck.Core.Models;

namespace Unstuck.Core.Engine;

/// <summary>
/// Real, modular diagnostic engine that investigates network connectivity layer-by-layer.
/// </summary>
public sealed class ConnectivityDiagnosticEngine : IDiagnosticEngine
{
    private static readonly string[] DefaultDnsTestDomains =
    [
        "example.com",
        "cloudflare.com",
        "microsoft.com"
    ];

    private readonly IAdapterProbe _adapterProbe;
    private readonly IGatewayProbe _gatewayProbe;
    private readonly IDnsProbe _dnsProbe;
    private readonly IInternetProbe _internetProbe;
    private readonly IHttpsProbe _httpsProbe;
    private readonly IStabilityProbe? _stabilityProbe;
    private readonly IRouteProbe? _routeProbe;
    private readonly IDiagnosisInterpreter _interpreter;
    private readonly TimeSpan _stepTimeout;

    public bool IsSimulated => false;

    public ConnectivityDiagnosticEngine(
        IAdapterProbe adapterProbe,
        IGatewayProbe gatewayProbe,
        IDnsProbe dnsProbe,
        IInternetProbe internetProbe,
        IHttpsProbe httpsProbe,
        IDiagnosisInterpreter? interpreter = null,
        IStabilityProbe? stabilityProbe = null,
        IRouteProbe? routeProbe = null,
        TimeSpan? stepTimeout = null)
    {
        _adapterProbe = adapterProbe;
        _gatewayProbe = gatewayProbe;
        _dnsProbe = dnsProbe;
        _internetProbe = internetProbe;
        _httpsProbe = httpsProbe;
        _interpreter = interpreter ?? new RulesBasedDiagnosisInterpreter();
        _stabilityProbe = stabilityProbe;
        _routeProbe = routeProbe;
        _stepTimeout = stepTimeout ?? TimeSpan.FromSeconds(5);
    }

    public Task<NetworkSnapshot> GetCurrentSnapshotAsync(CancellationToken cancellationToken = default)
        => _adapterProbe.InspectActiveAdapterAsync(cancellationToken);

    public async Task<DiagnosticSession> RunDiagnosticsAsync(
        SimulatedScenario? scenario = null,
        IProgress<DiagnosticProgressUpdate>? progress = null,
        CancellationToken cancellationToken = default)
    {
        const int totalSteps = 6;
        var startedAt = DateTimeOffset.Now;
        var results = new List<DiagnosticResult>(totalSteps);
        var findings = new List<Finding>();

        // STEP 1: Network Adapter
        progress?.Report(new DiagnosticProgressUpdate(1, totalSteps, "Network Adapter", ConnectionLayer.Device, DiagnosticStatus.Running, "Inspecting active network adapters..."));
        var stepStart = DateTimeOffset.Now;
        var snapshot = await _adapterProbe.InspectActiveAdapterAsync(cancellationToken);
        var hasActiveAdapter = !string.Equals(snapshot.ConnectionType, "Disconnected", StringComparison.OrdinalIgnoreCase)
                               && !string.Equals(snapshot.ConnectionType, "Unknown", StringComparison.OrdinalIgnoreCase);

        var adapterResult = new DiagnosticResult
        {
            DiagnosticId = "step-adapter",
            Name = "Network Adapter",
            Layer = ConnectionLayer.Device,
            Status = hasActiveAdapter ? DiagnosticStatus.Passed : DiagnosticStatus.Failed,
            StartedAt = stepStart,
            CompletedAt = DateTimeOffset.Now,
            Summary = hasActiveAdapter
                ? $"Active {snapshot.ConnectionType} adapter detected"
                : "No active network adapter connected",
            Details = hasActiveAdapter
                ? $"{snapshot.AdapterName} is up ({snapshot.ConnectionType})."
                : "No enabled Wi-Fi or Ethernet adapter currently has a link.",
            TechnicalDetails = $"Adapter={snapshot.AdapterName}, Type={snapshot.ConnectionType}, Speed={snapshot.LinkSpeedMbps?.ToString() ?? "N/A"} Mbps",
            FailureReason = hasActiveAdapter ? null : "No active network link",
            Confidence = DiagnosticConfidence.High,
            Evidence = [hasActiveAdapter ? $"Adapter '{snapshot.AdapterName}' is operational." : "All physical network adapters appear disconnected or disabled."]
        };
        results.Add(adapterResult);
        progress?.Report(new DiagnosticProgressUpdate(1, totalSteps, "Network Adapter", ConnectionLayer.Device, adapterResult.Status, adapterResult.Summary, adapterResult));

        if (!hasActiveAdapter)
        {
            AddSkippedSteps(results, progress, totalSteps, 2, "Skipped because no network adapter is connected.");
            findings.Add(new Finding
            {
                Id = "finding-no-adapter",
                Title = "No active network connection",
                PlainLanguageExplanation = "Your computer does not appear to be connected to Wi-Fi or Ethernet.",
                LikelyCause = "Wi-Fi may be turned off, an Ethernet cable may be unplugged, or Airplane Mode is enabled.",
                Evidence = ["No operational Wi-Fi or Ethernet adapter with an active link was found."],
                Confidence = DiagnosticConfidence.High,
                RecommendedNextStep = "Check that Wi-Fi is enabled or your Ethernet cable is plugged in.",
                TechnicalExplanation = adapterResult.TechnicalDetails,
                Severity = DiagnosticStatus.Failed
            });

            return BuildSession(startedAt, ConnectionOverallState.NoInternet, "Not connected to a network", "No active Wi-Fi or Ethernet connection was detected.", "This appears to be local to your PC—no active Wi-Fi or Ethernet link was found.", snapshot, results, findings);
        }

        // STEP 2: Local Network Configuration
        progress?.Report(new DiagnosticProgressUpdate(2, totalSteps, "Local Network", ConnectionLayer.LocalNetwork, DiagnosticStatus.Running, "Checking local IP and gateway configuration..."));
        stepStart = DateTimeOffset.Now;
        var hasIp = !string.IsNullOrWhiteSpace(snapshot.LocalIpAddress);
        var isApipa = snapshot.LocalIpAddress?.StartsWith("169.254.", StringComparison.Ordinal) == true;
        var hasGateway = !string.IsNullOrWhiteSpace(snapshot.DefaultGateway);
        var localOk = hasIp && !isApipa && hasGateway;

        var localResult = new DiagnosticResult
        {
            DiagnosticId = "step-local",
            Name = "Local Network",
            Layer = ConnectionLayer.LocalNetwork,
            Status = localOk ? DiagnosticStatus.Passed : DiagnosticStatus.Failed,
            StartedAt = stepStart,
            CompletedAt = DateTimeOffset.Now,
            Summary = localOk
                ? "Valid local IP configuration"
                : isApipa ? "Self-assigned IP address (DHCP failed)" : "Missing IP or default gateway",
            Details = localOk
                ? $"IP {snapshot.LocalIpAddress} with gateway {snapshot.DefaultGateway}."
                : "Your PC does not have a valid router/gateway configuration.",
            TechnicalDetails = $"IPv4={snapshot.LocalIpAddress ?? "None"}, Mask={snapshot.SubnetMask ?? "None"}, Gateway={snapshot.DefaultGateway ?? "None"}, DHCP={snapshot.IsDhcpEnabled}",
            FailureReason = localOk ? null : (isApipa ? "APIPA address (169.254.x.x)" : "Missing IP or gateway"),
            Confidence = DiagnosticConfidence.High,
            Evidence = [localOk ? $"Local IP {snapshot.LocalIpAddress} and gateway {snapshot.DefaultGateway} configured." : $"IP={snapshot.LocalIpAddress ?? "None"}, Gateway={snapshot.DefaultGateway ?? "None"}"]
        };
        results.Add(localResult);
        progress?.Report(new DiagnosticProgressUpdate(2, totalSteps, "Local Network", ConnectionLayer.LocalNetwork, localResult.Status, localResult.Summary, localResult));

        if (!localOk)
        {
            AddSkippedSteps(results, progress, totalSteps, 3, "Skipped because local IP configuration is invalid.");
            findings.Add(new Finding
            {
                Id = "finding-local-ip",
                Title = isApipa ? "Unable to get an IP address from your router" : "Missing local network configuration",
                PlainLanguageExplanation = "Your device is connected to the network hardware, but it did not receive a valid local address or router address.",
                LikelyCause = "Your router's DHCP service may not be responding.",
                Evidence = localResult.Evidence,
                Confidence = DiagnosticConfidence.High,
                RecommendedNextStep = "Disconnect and reconnect to the network, or restart your router.",
                TechnicalExplanation = localResult.TechnicalDetails,
                Severity = DiagnosticStatus.Failed
            });

            return BuildSession(startedAt, ConnectionOverallState.NoInternet, "Local network setup incomplete", "Your PC could not obtain a valid local network configuration.", "This appears to be local to your PC or router—Windows could not obtain a valid IP configuration.", snapshot, results, findings);
        }

        // STEP 3: Router / Gateway
        progress?.Report(new DiagnosticProgressUpdate(3, totalSteps, "Router / Gateway", ConnectionLayer.Gateway, DiagnosticStatus.Running, $"Checking router ({snapshot.DefaultGateway})..."));
        stepStart = DateTimeOffset.Now;
        var gw = await _gatewayProbe.CheckGatewayAsync(snapshot.DefaultGateway!, _stepTimeout, cancellationToken);
        var gwStatus = gw.Reachable
            ? (gw.Received < gw.Sent ? DiagnosticStatus.Warning : DiagnosticStatus.Passed)
            : DiagnosticStatus.Failed;

        var gwResult = new DiagnosticResult
        {
            DiagnosticId = "step-gateway",
            Name = "Router / Gateway",
            Layer = ConnectionLayer.Gateway,
            Status = gwStatus,
            StartedAt = stepStart,
            CompletedAt = DateTimeOffset.Now,
            Summary = gw.Reachable
                ? $"Router is reachable ({gw.AverageLatencyMs:F0} ms)"
                : "Router did not respond",
            Details = gw.Reachable
                ? $"Received {gw.Received} of {gw.Sent} replies from {snapshot.DefaultGateway}."
                : $"No response from default gateway {snapshot.DefaultGateway}.",
            TechnicalDetails = $"Gateway={snapshot.DefaultGateway}, Sent={gw.Sent}, Recv={gw.Received}, AvgRtt={gw.AverageLatencyMs?.ToString("F1") ?? "N/A"} ms, Error={gw.ErrorMessage ?? "None"}",
            FailureReason = gw.Reachable ? null : "Gateway unreachable",
            Confidence = gw.Reachable ? DiagnosticConfidence.High : DiagnosticConfidence.Medium,
            Evidence = [$"ICMP to {snapshot.DefaultGateway}: {gw.Received}/{gw.Sent} replies."]
        };
        results.Add(gwResult);
        progress?.Report(new DiagnosticProgressUpdate(3, totalSteps, "Router / Gateway", ConnectionLayer.Gateway, gwResult.Status, gwResult.Summary, gwResult));

        // STEP 4: DNS Resolution (run even if gateway ICMP failed—some routers block ping!)
        progress?.Report(new DiagnosticProgressUpdate(4, totalSteps, "DNS Resolution", ConnectionLayer.Dns, DiagnosticStatus.Running, "Testing website name lookup (DNS)..."));
        stepStart = DateTimeOffset.Now;
        var dns = await _dnsProbe.CheckDnsAsync(DefaultDnsTestDomains, _stepTimeout, cancellationToken);
        var dnsStatus = dns.AllFailed
            ? DiagnosticStatus.Failed
            : dns.SucceededCount < dns.DomainResults.Count
                ? DiagnosticStatus.Warning
                : DiagnosticStatus.Passed;

        var dnsResult = new DiagnosticResult
        {
            DiagnosticId = "step-dns",
            Name = "DNS Resolution",
            Layer = ConnectionLayer.Dns,
            Status = dnsStatus,
            StartedAt = stepStart,
            CompletedAt = DateTimeOffset.Now,
            Summary = dns.AllFailed
                ? "Website name lookup (DNS) failed"
                : dns.SucceededCount < dns.DomainResults.Count
                    ? $"Partial DNS success ({dns.SucceededCount}/{dns.DomainResults.Count} domains)"
                    : "DNS resolution is working",
            Details = dns.AllFailed
                ? "None of the tested domain names could be resolved."
                : $"Resolved {dns.SucceededCount} of {dns.DomainResults.Count} diagnostic domains.",
            TechnicalDetails = string.Join("; ", dns.DomainResults.Select(d => $"{d.Domain}:{(d.Succeeded ? $"{d.DurationMs:F0}ms" : d.ErrorMessage ?? "Fail")}")),
            FailureReason = dns.AllFailed ? "All DNS lookups failed" : null,
            Confidence = DiagnosticConfidence.High,
            Evidence = dns.DomainResults.Select(d => $"{d.Domain}: {(d.Succeeded ? $"resolved ({d.DurationMs:F0} ms)" : $"failed ({d.ErrorMessage})")}").ToList()
        };
        results.Add(dnsResult);
        progress?.Report(new DiagnosticProgressUpdate(4, totalSteps, "DNS Resolution", ConnectionLayer.Dns, dnsResult.Status, dnsResult.Summary, dnsResult));

        // STEP 5: Internet Connectivity & Captive Portal
        progress?.Report(new DiagnosticProgressUpdate(5, totalSteps, "Internet Connectivity", ConnectionLayer.Internet, DiagnosticStatus.Running, "Checking external internet reachability..."));
        stepStart = DateTimeOffset.Now;
        var internet = await _internetProbe.CheckInternetAsync(_stepTimeout, cancellationToken);
        var internetStatus = internet.CaptivePortalDetected
            ? DiagnosticStatus.Warning
            : internet.DirectIpReachable
                ? DiagnosticStatus.Passed
                : DiagnosticStatus.Failed;

        var internetResult = new DiagnosticResult
        {
            DiagnosticId = "step-internet",
            Name = "Internet Connectivity",
            Layer = ConnectionLayer.Internet,
            Status = internetStatus,
            StartedAt = stepStart,
            CompletedAt = DateTimeOffset.Now,
            Summary = internet.CaptivePortalDetected
                ? "Wi-Fi sign-in (captive portal) detected"
                : internet.DirectIpReachable
                    ? $"External internet is reachable ({internet.DirectIpLatencyMs:F0} ms)"
                    : "Cannot reach external internet",
            Details = internet.CaptivePortalDetected
                ? "The network redirected our connectivity check to a sign-in page."
                : internet.DirectIpReachable
                    ? "Direct external IP connectivity succeeded."
                    : "External IP connectivity checks failed.",
            TechnicalDetails = $"DirectIP={internet.DirectIpReachable}, Latency={internet.DirectIpLatencyMs?.ToString("F1") ?? "N/A"} ms, CaptivePortal={internet.CaptivePortalDetected}, Location={internet.CaptivePortalLocation ?? "None"}, Error={internet.ErrorMessage ?? "None"}",
            FailureReason = internet.CaptivePortalDetected ? "Captive portal" : (internet.DirectIpReachable ? null : "External IP unreachable"),
            Confidence = DiagnosticConfidence.High,
            Evidence = [internet.DirectIpReachable ? "Direct TCP/443 reachability to external IP succeeded." : $"Direct external IP check failed: {internet.ErrorMessage ?? "Timeout"}"]
        };
        results.Add(internetResult);
        progress?.Report(new DiagnosticProgressUpdate(5, totalSteps, "Internet Connectivity", ConnectionLayer.Internet, internetResult.Status, internetResult.Summary, internetResult));

        // STEP 6: HTTPS / TLS
        progress?.Report(new DiagnosticProgressUpdate(6, totalSteps, "HTTPS & TLS", ConnectionLayer.Https, DiagnosticStatus.Running, "Testing secure HTTPS connectivity..."));
        stepStart = DateTimeOffset.Now;
        DiagnosticResult httpsResult;
        HttpsCheckResult? httpsOutcome = null;
        if (dns.AllFailed || !internet.DirectIpReachable || internet.CaptivePortalDetected)
        {
            httpsResult = new DiagnosticResult
            {
                DiagnosticId = "step-https",
                Name = "HTTPS & TLS",
                Layer = ConnectionLayer.Https,
                Status = DiagnosticStatus.Skipped,
                StartedAt = stepStart,
                CompletedAt = DateTimeOffset.Now,
                Summary = "Skipped due to earlier connectivity issue",
                Details = "HTTPS requires working DNS and external internet access.",
                TechnicalDetails = "Skipped",
                Confidence = DiagnosticConfidence.High
            };
        }
        else
        {
            httpsOutcome = await _httpsProbe.CheckHttpsAsync(_stepTimeout, cancellationToken);
            httpsResult = new DiagnosticResult
            {
                DiagnosticId = "step-https",
                Name = "HTTPS & TLS",
                Layer = ConnectionLayer.Https,
                Status = httpsOutcome.Succeeded ? DiagnosticStatus.Passed : DiagnosticStatus.Failed,
                StartedAt = stepStart,
                CompletedAt = DateTimeOffset.Now,
                Summary = httpsOutcome.Succeeded
                    ? $"Secure HTTPS is working ({httpsOutcome.LatencyMs:F0} ms)"
                    : httpsOutcome.TlsError ? "HTTPS certificate or TLS error" : "HTTPS request failed",
                Details = httpsOutcome.Succeeded
                    ? "Encrypted HTTPS connection succeeded."
                    : httpsOutcome.ErrorMessage ?? "Could not complete HTTPS request.",
                TechnicalDetails = $"Succeeded={httpsOutcome.Succeeded}, TlsError={httpsOutcome.TlsError}, Latency={httpsOutcome.LatencyMs?.ToString("F1") ?? "N/A"} ms, Error={httpsOutcome.ErrorMessage ?? "None"}",
                FailureReason = httpsOutcome.Succeeded ? null : (httpsOutcome.TlsError ? "TLS/Certificate failure" : "HTTPS failure"),
                Confidence = DiagnosticConfidence.High,
                Evidence = [httpsOutcome.Succeeded ? $"HTTPS handshake completed in {httpsOutcome.LatencyMs:F0} ms." : $"HTTPS error: {httpsOutcome.ErrorMessage}"]
            };
        }

        results.Add(httpsResult);
        progress?.Report(new DiagnosticProgressUpdate(6, totalSteps, "HTTPS & TLS", ConnectionLayer.Https, httpsResult.Status, httpsResult.Summary, httpsResult));

        // STEP 7 (Optional / Bounded): Stability & Packet Loss
        StabilityCheckResult? stabilityOutcome = null;
        if (_stabilityProbe is not null && internet.DirectIpReachable && !internet.CaptivePortalDetected)
        {
            stepStart = DateTimeOffset.Now;
            stabilityOutcome = await _stabilityProbe.CheckStabilityAsync(_stepTimeout, cancellationToken);
            var stabilityStatus = stabilityOutcome.PacketLossPercent > 10 || (stabilityOutcome.JitterMs ?? 0) > 50
                ? DiagnosticStatus.Warning
                : DiagnosticStatus.Passed;

            results.Add(new DiagnosticResult
            {
                DiagnosticId = "step-stability",
                Name = "Stability & Packet Loss",
                Layer = ConnectionLayer.Internet,
                Status = stabilityStatus,
                StartedAt = stepStart,
                CompletedAt = DateTimeOffset.Now,
                Summary = stabilityOutcome.PacketLossPercent > 0
                    ? $"{stabilityOutcome.PacketLossPercent:F0}% packet loss (avg {stabilityOutcome.AverageLatencyMs:F0} ms)"
                    : $"0% packet loss (avg {stabilityOutcome.AverageLatencyMs:F0} ms, jitter {stabilityOutcome.JitterMs:F0} ms)",
                Details = $"Sent {stabilityOutcome.Sent} sample probes to {stabilityOutcome.TargetHost}.",
                TechnicalDetails = $"Target={stabilityOutcome.TargetHost}, Sent={stabilityOutcome.Sent}, Recv={stabilityOutcome.Received}, Loss={stabilityOutcome.PacketLossPercent:F1}%, Min/Avg/Max={stabilityOutcome.MinLatencyMs:F0}/{stabilityOutcome.AverageLatencyMs:F0}/{stabilityOutcome.MaxLatencyMs:F0} ms, Jitter={stabilityOutcome.JitterMs:F1} ms",
                Confidence = DiagnosticConfidence.Medium,
                Evidence = [$"Sampled {stabilityOutcome.Sent} probes to {stabilityOutcome.TargetHost}."]
            });
        }

        var outcome = _interpreter.Interpret(new DiagnosticEvidenceBundle(
            snapshot,
            hasActiveAdapter,
            localOk,
            isApipa,
            gw,
            dns,
            internet,
            httpsOutcome,
            stabilityOutcome));

        return BuildSession(startedAt, outcome.OverallState, outcome.Headline, outcome.Subheadline, outcome.IsItJustMeSummary, snapshot, results, [.. outcome.Findings]);
    }

    private static void AddSkippedSteps(
        List<DiagnosticResult> results,
        IProgress<DiagnosticProgressUpdate>? progress,
        int totalSteps,
        int startStep,
        string reason)
    {
        var remaining = new (string Id, string Name, ConnectionLayer Layer)[]
        {
            ("step-local", "Local Network", ConnectionLayer.LocalNetwork),
            ("step-gateway", "Router / Gateway", ConnectionLayer.Gateway),
            ("step-dns", "DNS Resolution", ConnectionLayer.Dns),
            ("step-internet", "Internet Connectivity", ConnectionLayer.Internet),
            ("step-https", "HTTPS & TLS", ConnectionLayer.Https)
        };

        var idx = startStep;
        foreach (var item in remaining.Skip(startStep - 2))
        {
            var r = new DiagnosticResult
            {
                DiagnosticId = item.Id,
                Name = item.Name,
                Layer = item.Layer,
                Status = DiagnosticStatus.Skipped,
                StartedAt = DateTimeOffset.Now,
                CompletedAt = DateTimeOffset.Now,
                Summary = reason,
                Confidence = DiagnosticConfidence.High
            };
            results.Add(r);
            progress?.Report(new DiagnosticProgressUpdate(idx++, totalSteps, item.Name, item.Layer, DiagnosticStatus.Skipped, reason, r));
        }
    }

    private static DiagnosticSession BuildSession(
        DateTimeOffset startedAt,
        ConnectionOverallState overall,
        string headline,
        string subheadline,
        string isItJustMeSummary,
        NetworkSnapshot snapshot,
        List<DiagnosticResult> results,
        List<Finding> findings)
    {
        return new DiagnosticSession
        {
            SessionId = Guid.NewGuid(),
            StartedAt = startedAt,
            CompletedAt = DateTimeOffset.Now,
            OverallState = overall,
            Headline = headline,
            Subheadline = subheadline,
            IsItJustMeSummary = isItJustMeSummary,
            IsSimulated = false,
            ScenarioLabel = "Live",
            Snapshot = snapshot,
            Results = results,
            Findings = findings
        };
    }
}
