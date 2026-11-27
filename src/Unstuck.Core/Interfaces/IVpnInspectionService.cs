namespace Unstuck.Core.Interfaces;

public sealed record VpnAdapterInfo(
    string Name,
    string Description,
    string InterfaceType,
    string Status,
    string? IpAddress,
    IReadOnlyList<string> DnsServers);

public sealed record VpnInspectionResult(
    bool IsVpnActive,
    bool IsProxyConfigured,
    string? ProxyServer,
    IReadOnlyList<VpnAdapterInfo> VpnAdapters,
    string Summary,
    DateTimeOffset CheckedAt);

public interface IVpnInspectionService
{
    Task<VpnInspectionResult> InspectAsync(CancellationToken cancellationToken = default);
}
