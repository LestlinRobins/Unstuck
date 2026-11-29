namespace Unstuck.Core.Interfaces;

public sealed record VpnAdapterInfo(
    string Name,
    string Description,
    string InterfaceType,
    string Status,
    string? IpAddress,
    IReadOnlyList<string> DnsServers);

public sealed record VpnExitInfo(
    string? PublicIp,
    string? CountryCode,
    string? WarpStatus,
    string? ErrorMessage = null);

public sealed record VpnInspectionResult(
    bool IsVpnActive,
    string DetectedProvider,
    bool IsProxyConfigured,
    string? ProxyServer,
    IReadOnlyList<VpnAdapterInfo> VpnAdapters,
    string Summary,
    DateTimeOffset CheckedAt);

public sealed record WarpCliStatus(
    bool IsInstalled,
    bool IsConnected,
    string StatusText);

public interface IVpnInspectionService
{
    Task<VpnInspectionResult> InspectAsync(CancellationToken cancellationToken = default);
    Task<VpnExitInfo> CheckExitNodeAsync(CancellationToken cancellationToken = default);
    Task<WarpCliStatus> GetWarpStatusAsync(CancellationToken cancellationToken = default);
    Task<(bool Succeeded, string Message)> SetWarpConnectedAsync(bool connect, CancellationToken cancellationToken = default);
}
