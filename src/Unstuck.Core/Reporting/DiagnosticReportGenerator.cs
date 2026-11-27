using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Unstuck.Core.Models;

namespace Unstuck.Core.Reporting;

public sealed partial class DiagnosticReportGenerator
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    [GeneratedRegex(@"\b(?:\d{1,3}\.){3}\d{1,3}\b")]
    private static partial Regex Ipv4Regex();

    [GeneratedRegex(@"\b(?:[0-9a-fA-F]{1,4}:){2,7}[0-9a-fA-F]{0,4}\b")]
    private static partial Regex Ipv6Regex();

    public string FormatMarkdown(DiagnosticSession session, bool redactSensitiveInfo)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Unstuck Diagnostic Report");
        sb.AppendLine();
        sb.AppendLine($"- **Date:** {session.StartedAt:yyyy-MM-dd HH:mm:ss zzz}");
        sb.AppendLine($"- **OS:** {Environment.OSVersion.VersionString}");
        sb.AppendLine($"- **Overall Status:** {session.OverallState}");
        sb.AppendLine($"- **Summary:** {Sanitize(session.Headline, session.Snapshot, redactSensitiveInfo)}");
        if (session.IsSimulated)
        {
            sb.AppendLine("- **Mode:** Simulated Preview");
        }
        sb.AppendLine();

        sb.AppendLine("## Connection Snapshot");
        sb.AppendLine($"- **Adapter:** {(redactSensitiveInfo ? "[REDACTED_ADAPTER]" : session.Snapshot.AdapterName)}");
        sb.AppendLine($"- **Type:** {session.Snapshot.ConnectionType}");
        if (!string.IsNullOrWhiteSpace(session.Snapshot.Ssid))
        {
            sb.AppendLine($"- **Wi-Fi SSID:** {(redactSensitiveInfo ? "[REDACTED_SSID]" : session.Snapshot.Ssid)}");
        }
        sb.AppendLine($"- **IPv4:** {(redactSensitiveInfo ? "[REDACTED_IP]" : session.Snapshot.LocalIpAddress ?? "None")}");
        sb.AppendLine($"- **Default Gateway:** {(redactSensitiveInfo ? "[REDACTED_IP]" : session.Snapshot.DefaultGateway ?? "None")}");
        sb.AppendLine($"- **DNS Servers:** {(redactSensitiveInfo ? "[REDACTED_DNS]" : (session.Snapshot.DnsServers.Count > 0 ? string.Join(", ", session.Snapshot.DnsServers) : "None"))}");
        sb.AppendLine();

        if (session.Findings.Count > 0)
        {
            sb.AppendLine("## Findings");
            foreach (var f in session.Findings)
            {
                sb.AppendLine($"### {f.Title} (Confidence: {f.Confidence})");
                sb.AppendLine(Sanitize(f.PlainLanguageExplanation, session.Snapshot, redactSensitiveInfo));
                sb.AppendLine($"- **Likely cause:** {Sanitize(f.LikelyCause, session.Snapshot, redactSensitiveInfo)}");
                sb.AppendLine($"- **Recommended next step:** {Sanitize(f.RecommendedNextStep, session.Snapshot, redactSensitiveInfo)}");
                if (f.Evidence.Count > 0)
                {
                    sb.AppendLine("- **Evidence:**");
                    foreach (var ev in f.Evidence)
                    {
                        sb.AppendLine($"  - {Sanitize(ev, session.Snapshot, redactSensitiveInfo)}");
                    }
                }
                sb.AppendLine();
            }
        }

        sb.AppendLine("## Checks Performed");
        foreach (var r in session.Results)
        {
            sb.AppendLine($"- **{r.Name}** [{r.Status}]: {Sanitize(r.Summary, session.Snapshot, redactSensitiveInfo)}");
            if (!string.IsNullOrWhiteSpace(r.TechnicalDetails))
            {
                sb.AppendLine($"  - Technical: `{Sanitize(r.TechnicalDetails, session.Snapshot, redactSensitiveInfo)}`");
            }
        }

        return sb.ToString();
    }

    public string FormatJson(DiagnosticSession session, bool redactSensitiveInfo)
    {
        var raw = JsonSerializer.Serialize(session, JsonOptions);
        return redactSensitiveInfo ? Sanitize(raw, session.Snapshot, true) : raw;
    }

    private static string Sanitize(string input, NetworkSnapshot snapshot, bool redact)
    {
        if (!redact || string.IsNullOrEmpty(input))
        {
            return input;
        }

        var text = input;
        if (!string.IsNullOrWhiteSpace(snapshot.Ssid))
        {
            text = text.Replace(snapshot.Ssid, "[REDACTED_SSID]", StringComparison.Ordinal);
        }

        if (!string.IsNullOrWhiteSpace(snapshot.AdapterName) && snapshot.AdapterName != "None")
        {
            text = text.Replace(snapshot.AdapterName, "[REDACTED_ADAPTER]", StringComparison.Ordinal);
        }

        text = Ipv4Regex().Replace(text, "[REDACTED_IP]");
        text = Ipv6Regex().Replace(text, "[REDACTED_IP]");
        return text;
    }
}
