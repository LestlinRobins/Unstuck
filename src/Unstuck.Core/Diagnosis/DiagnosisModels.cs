using Unstuck.Core.Interfaces;
using Unstuck.Core.Models;

namespace Unstuck.Core.Diagnosis;

public sealed record DiagnosticEvidenceBundle(
    NetworkSnapshot Snapshot,
    bool HasActiveAdapter,
    bool HasValidLocalIp,
    bool IsApipaAddress,
    GatewayCheckResult? Gateway,
    DnsCheckResult? Dns,
    InternetCheckResult? Internet,
    HttpsCheckResult? Https,
    StabilityCheckResult? Stability = null,
    RouteCheckResult? Route = null);

public sealed record DiagnosisOutcome(
    ConnectionOverallState OverallState,
    string Headline,
    string Subheadline,
    string IsItJustMeSummary,
    IReadOnlyList<Finding> Findings);

public interface IDiagnosisInterpreter
{
    DiagnosisOutcome Interpret(DiagnosticEvidenceBundle evidence);
}
