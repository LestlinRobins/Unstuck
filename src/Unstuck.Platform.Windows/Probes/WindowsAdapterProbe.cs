using System.Net.NetworkInformation;
using System.Net.Sockets;
using Unstuck.Core.Interfaces;
using Unstuck.Core.Models;
using Windows.Networking.Connectivity;

namespace Unstuck.Platform.Windows.Probes;

public sealed class WindowsAdapterProbe : IAdapterProbe
{
    public async Task<NetworkSnapshot> InspectActiveAdapterAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var interfaces = NetworkInterface.GetAllNetworkInterfaces()
            .Where(ni =>
                ni.OperationalStatus == OperationalStatus.Up &&
                ni.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                ni.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
            .OrderByDescending(ni => ni.GetIPProperties().GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))
            .ThenByDescending(ni => ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet || ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
            .ToList();

        var active = interfaces.FirstOrDefault();
        if (active is null)
        {
            return new NetworkSnapshot
            {
                AdapterName = "None",
                ConnectionType = "Disconnected",
                IsSimulated = false
            };
        }

        var ipProps = active.GetIPProperties();
        var ipv4Info = ipProps.UnicastAddresses
            .FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork);
        var ipv6Info = ipProps.UnicastAddresses
            .FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetworkV6 && !u.Address.IsIPv6LinkLocal)
            ?? ipProps.UnicastAddresses.FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetworkV6);

        var gateway = ipProps.GatewayAddresses
            .FirstOrDefault(g => g.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString()
            ?? ipProps.GatewayAddresses.FirstOrDefault()?.Address.ToString();

        var dnsServers = ipProps.DnsAddresses
            .Select(d => d.ToString())
            .Distinct()
            .ToList();

        var isWifi = active.NetworkInterfaceType == NetworkInterfaceType.Wireless80211;
        var connectionType = isWifi ? "Wi-Fi"
            : active.NetworkInterfaceType == NetworkInterfaceType.Ethernet ? "Ethernet"
            : active.NetworkInterfaceType.ToString();

        string? ssid = null;
        int? signalPercent = null;
        string? band = null;
        if (isWifi)
        {
            (ssid, signalPercent, band) = await TryGetWifiProfileDetailsAsync();
        }

        var isDhcp = false;
        try
        {
            isDhcp = ipProps.GetIPv4Properties()?.IsDhcpEnabled ?? false;
        }
        catch
        {
            // IPv4 properties may be unavailable on some adapters
        }

        var speedMbps = active.Speed > 0 ? (int?)(active.Speed / 1_000_000) : null;

        return new NetworkSnapshot
        {
            AdapterName = active.Description,
            ConnectionType = connectionType,
            Ssid = ssid,
            SignalQualityPercent = signalPercent,
            Band = band,
            LocalIpAddress = ipv4Info?.Address.ToString(),
            SubnetMask = ipv4Info?.IPv4Mask?.ToString(),
            DefaultGateway = gateway,
            DnsServers = dnsServers,
            IsDhcpEnabled = isDhcp,
            Ipv6Address = ipv6Info?.Address.ToString(),
            LinkSpeedMbps = speedMbps,
            IsSimulated = false
        };
    }

    private static async Task<(string? Ssid, int? SignalPercent, string? Band)> TryGetWifiProfileDetailsAsync()
    {
        string? ssid = null;
        int? percent = null;
        string? band = null;

        try
        {
            var profile = NetworkInformation.GetInternetConnectionProfile();
            if (profile is not null && profile.IsWlanConnectionProfile)
            {
                var rawSsid = profile.WlanConnectionProfileDetails?.GetConnectedSsid();
                if (!string.IsNullOrWhiteSpace(rawSsid))
                {
                    ssid = rawSsid;
                }

                var bars = profile.GetSignalBars();
                if (bars.HasValue)
                {
                    percent = Math.Clamp(bars.Value * 20, 0, 100);
                }
            }
        }
        catch
        {
            // Ignore profile errors
        }

        try
        {
            var adapters = await global::Windows.Devices.WiFi.WiFiAdapter.FindAllAdaptersAsync();
            var wifi = adapters.FirstOrDefault();
            if (wifi?.NetworkReport is not null && !string.IsNullOrWhiteSpace(ssid))
            {
                var match = wifi.NetworkReport.AvailableNetworks
                    .FirstOrDefault(n => string.Equals(n.Ssid, ssid, StringComparison.Ordinal));
                if (match is not null)
                {
                    var khz = match.ChannelCenterFrequencyInKilohertz;
                    band = khz switch
                    {
                        >= 5925000 => "6 GHz",
                        >= 5000000 => "5 GHz",
                        >= 2400000 => "2.4 GHz",
                        _ => null
                    };
                }
            }
        }
        catch
        {
            // WiFiAdapter access may require location capability on some Windows configurations
        }

        return (ssid, percent, band);
    }
}
