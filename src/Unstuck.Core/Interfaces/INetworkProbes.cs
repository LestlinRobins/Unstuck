using Unstuck.Core.Models;

namespace Unstuck.Core.Interfaces;

public sealed record GatewayCheckResult(
    bool Reachable,
    int Sent,
    int Received,
    double? AverageLatencyMs,
    string? ErrorMessage);

public sealed record DnsDomainResult(
    string Domain,
    bool Succeeded,
    double DurationMs,
    int AddressCount,
    string? ErrorMessage);

public sealed record DnsCheckResult(
    IReadOnlyList<DnsDomainResult> DomainResults)
{
    public int SucceededCount => DomainResults.Count(d => d.Succeeded);
    public bool AllFailed => DomainResults.Count > 0 && SucceededCount == 0;
    public bool AnySucceeded => SucceededCount > 0;
}

public sealed record InternetCheckResult(
    bool DirectIpReachable,
    double? DirectIpLatencyMs,
    bool CaptivePortalDetected,
    string? CaptivePortalLocation,
    string? ErrorMessage);

public sealed record HttpsCheckResult(
    bool Succeeded,
    double? LatencyMs,
    bool TlsError,
    string? ErrorMessage);

public sealed record StabilityCheckResult(
    int Sent,
    int Received,
    double PacketLossPercent,
    double? MinLatencyMs,
    double? AverageLatencyMs,
    double? MaxLatencyMs,
    double? JitterMs,
    string TargetHost);

public sealed record RouteHopResult(
    int HopNumber,
    string? Address,
    double? RoundtripMs,
    bool TimedOut);

public sealed record RouteCheckResult(
    string TargetHost,
    bool CompletedToTarget,
    IReadOnlyList<RouteHopResult> Hops);

public interface IStabilityProbe
{
    Task<StabilityCheckResult> CheckStabilityAsync(TimeSpan timeout, CancellationToken cancellationToken = default);
}

public interface IRouteProbe
{
    Task<RouteCheckResult> TraceRouteAsync(int maxHops, TimeSpan hopTimeout, CancellationToken cancellationToken = default);
}

public interface IAdapterProbe
{
    Task<NetworkSnapshot> InspectActiveAdapterAsync(CancellationToken cancellationToken = default);
}

public interface IGatewayProbe
{
    Task<GatewayCheckResult> CheckGatewayAsync(string gatewayIp, TimeSpan timeout, CancellationToken cancellationToken = default);
}

public interface IDnsProbe
{
    Task<DnsCheckResult> CheckDnsAsync(IReadOnlyList<string> domains, TimeSpan timeout, CancellationToken cancellationToken = default);
}

public interface IInternetProbe
{
    Task<InternetCheckResult> CheckInternetAsync(TimeSpan timeout, CancellationToken cancellationToken = default);
}

public interface IHttpsProbe
{
    Task<HttpsCheckResult> CheckHttpsAsync(TimeSpan timeout, CancellationToken cancellationToken = default);
}
