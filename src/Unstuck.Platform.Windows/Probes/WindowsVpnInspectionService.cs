using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Win32;
using Unstuck.Core.Interfaces;

namespace Unstuck.Platform.Windows.Probes;

/// <summary>
/// Inspects Windows VPN/tunnel network adapters and system proxy settings.
/// </summary>
public sealed class WindowsVpnInspectionService : IVpnInspectionService
{
    private static readonly string[] VpnKeywords =
    [
        "vpn", "wireguard", "openvpn", "tap-", "tun", "tailscale",
        "nord", "proton", "expressvpn", "cisco", "anyconnect", "fortinet", "cloudflare warp"
    ];

    public Task<VpnInspectionResult> InspectAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var adapters = NetworkInterface.GetAllNetworkInterfaces()
            .Where(IsLikelyVpnOrTunnel)
            .Select(ni =>
            {
                var props = ni.GetIPProperties();
                var ip = props.UnicastAddresses
                    .FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString()
                    ?? props.UnicastAddresses.FirstOrDefault()?.Address.ToString();
                var dns = props.DnsAddresses.Select(d => d.ToString()).Distinct().ToList();

                return new VpnAdapterInfo(
                    ni.Name,
                    ni.Description,
                    ni.NetworkInterfaceType.ToString(),
                    ni.OperationalStatus.ToString(),
                    ip,
                    dns);
            })
            .ToList();

        var isVpnActive = adapters.Any(a => string.Equals(a.Status, "Up", StringComparison.OrdinalIgnoreCase));
        var (proxyEnabled, proxyServer) = ReadWindowsProxySettings();

        var summary = (isVpnActive, proxyEnabled) switch
        {
            (true, true) => "An active VPN tunnel and a Windows system proxy are both enabled. Either could affect routing or HTTPS.",
            (true, false) => "An active VPN tunnel is connected. If certain websites fail, try pausing your VPN to test.",
            (false, true) => $"A Windows system proxy is configured ({proxyServer ?? "enabled"}). If connections fail, verify your proxy settings.",
            _ => "No active VPN tunnel or Windows system proxy was detected."
        };

        return Task.FromResult(new VpnInspectionResult(
            isVpnActive,
            proxyEnabled,
            proxyServer,
            adapters,
            summary,
            DateTimeOffset.Now));
    }

    private static bool IsLikelyVpnOrTunnel(NetworkInterface ni)
    {
        if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback)
        {
            return false;
        }

        if (ni.NetworkInterfaceType is NetworkInterfaceType.Tunnel or NetworkInterfaceType.Ppp)
        {
            // Exclude built-in Teredo/6to4/ISATAP noise unless operational
            if (ni.Description.Contains("Teredo", StringComparison.OrdinalIgnoreCase)
                || ni.Description.Contains("6to4", StringComparison.OrdinalIgnoreCase)
                || ni.Description.Contains("isatap", StringComparison.OrdinalIgnoreCase))
            {
                return ni.OperationalStatus == OperationalStatus.Up;
            }
            return true;
        }

        return VpnKeywords.Any(k =>
            ni.Name.Contains(k, StringComparison.OrdinalIgnoreCase) ||
            ni.Description.Contains(k, StringComparison.OrdinalIgnoreCase));
    }

    private static (bool Enabled, string? Server) ReadWindowsProxySettings()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings");
            if (key is null)
            {
                return (false, null);
            }

            var enabled = key.GetValue("ProxyEnable") is int val && val == 1;
            var server = key.GetValue("ProxyServer") as string;
            return (enabled, string.IsNullOrWhiteSpace(server) ? null : server);
        }
        catch
        {
            return (false, null);
        }
    }
}
