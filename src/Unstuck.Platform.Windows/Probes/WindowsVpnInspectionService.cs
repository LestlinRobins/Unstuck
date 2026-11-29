using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Win32;
using Unstuck.Core.Interfaces;

namespace Unstuck.Platform.Windows.Probes;

/// <summary>
/// Inspects Windows VPN/tunnel adapters, known VPN providers (e.g. Cloudflare WARP, Tailscale),
/// system proxy settings, and optional exit-node trace.
/// </summary>
public sealed class WindowsVpnInspectionService : IVpnInspectionService
{
    private static readonly (string Keyword, string ProviderName)[] ProviderPatterns =
    [
        ("cloudflare", "Cloudflare WARP"),
        ("warp", "Cloudflare WARP"),
        ("tailscale", "Tailscale"),
        ("wireguard", "WireGuard"),
        ("openvpn", "OpenVPN"),
        ("proton", "Proton VPN"),
        ("nord", "NordVPN"),
        ("mullvad", "Mullvad VPN"),
        ("expressvpn", "ExpressVPN"),
        ("cisco", "Cisco AnyConnect"),
        ("anyconnect", "Cisco AnyConnect"),
        ("fortinet", "Fortinet")
    ];

    private static readonly (string ProcessName, string ProviderName)[] ProviderProcesses =
    [
        ("warp-svc", "Cloudflare WARP"),
        ("tailscaled", "Tailscale"),
        ("wireguard", "WireGuard"),
        ("openvpn", "OpenVPN"),
        ("mullvad-daemon", "Mullvad VPN"),
        ("nordvpn-service", "NordVPN"),
        ("ProtonVPNService", "Proton VPN")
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
        var provider = DetectProvider(adapters);
        var (proxyEnabled, proxyServer) = ReadWindowsProxySettings();

        var summary = (isVpnActive, proxyEnabled) switch
        {
            (true, true) => $"{provider} and a Windows system proxy are both active.",
            (true, false) => $"{provider} tunnel is active.",
            (false, true) => $"Windows system proxy configured ({proxyServer ?? "enabled"}).",
            _ => "No active VPN tunnel or system proxy detected."
        };

        return Task.FromResult(new VpnInspectionResult(
            isVpnActive,
            provider,
            proxyEnabled,
            proxyServer,
            adapters,
            summary,
            DateTimeOffset.Now));
    }

    public async Task<VpnExitInfo> CheckExitNodeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
            var trace = await client.GetStringAsync("https://1.1.1.1/cdn-cgi/trace", cancellationToken);

            string? ip = null;
            string? loc = null;
            string? warp = null;

            foreach (var line in trace.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (line.StartsWith("ip=", StringComparison.OrdinalIgnoreCase))
                    ip = line[3..];
                else if (line.StartsWith("loc=", StringComparison.OrdinalIgnoreCase))
                    loc = line[4..];
                else if (line.StartsWith("warp=", StringComparison.OrdinalIgnoreCase))
                    warp = line[5..];
            }

            return new VpnExitInfo(ip, loc, warp);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new VpnExitInfo(null, null, null, ex.Message);
        }
    }

    public async Task<WarpCliStatus> GetWarpStatusAsync(CancellationToken cancellationToken = default)
    {
        var exe = FindWarpCli();
        if (exe is null)
        {
            return new WarpCliStatus(false, false, "Cloudflare WARP is not installed");
        }

        var (ok, output) = await RunWarpCliAsync(exe, "status", cancellationToken);
        if (!ok)
        {
            return new WarpCliStatus(true, false, string.IsNullOrWhiteSpace(output) ? "Unavailable" : output);
        }

        var isConnected = output.Contains("Connected", StringComparison.OrdinalIgnoreCase)
                          && !output.Contains("Disconnected", StringComparison.OrdinalIgnoreCase);
        return new WarpCliStatus(true, isConnected, isConnected ? "Connected" : "Disconnected");
    }

    public async Task<(bool Succeeded, string Message)> SetWarpConnectedAsync(bool connect, CancellationToken cancellationToken = default)
    {
        var exe = FindWarpCli();
        if (exe is null)
        {
            return (false, "Cloudflare WARP (warp-cli.exe) was not found.");
        }

        var arg = connect ? "connect" : "disconnect";
        var (ok, output) = await RunWarpCliAsync(exe, arg, cancellationToken);
        return ok
            ? (true, connect ? "Cloudflare WARP connected." : "Cloudflare WARP disconnected.")
            : (false, string.IsNullOrWhiteSpace(output) ? $"warp-cli {arg} failed." : output);
    }

    private static string? FindWarpCli()
    {
        var defaultPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Cloudflare",
            "Cloudflare WARP",
            "warp-cli.exe");
        return File.Exists(defaultPath) ? defaultPath : null;
    }

    private static async Task<(bool Ok, string Output)> RunWarpCliAsync(
        string exePath,
        string argument,
        CancellationToken cancellationToken)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = argument,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }
            };

            process.Start();
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(8));
            await process.WaitForExitAsync(timeoutCts.Token);

            var stdout = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderr = await process.StandardError.ReadToEndAsync(cancellationToken);
            var text = string.IsNullOrWhiteSpace(stdout) ? stderr : stdout;
            return (process.ExitCode == 0, text.Trim());
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    private static string DetectProvider(IReadOnlyList<VpnAdapterInfo> adapters)
    {
        foreach (var adapter in adapters.Where(a => string.Equals(a.Status, "Up", StringComparison.OrdinalIgnoreCase)))
        {
            foreach (var (keyword, providerName) in ProviderPatterns)
            {
                if (adapter.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    adapter.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                {
                    return providerName;
                }
            }
        }

        try
        {
            var running = Process.GetProcesses().Select(p => p.ProcessName).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var (proc, providerName) in ProviderProcesses)
            {
                if (running.Contains(proc))
                {
                    return providerName;
                }
            }
        }
        catch
        {
            // Process enumeration may be restricted
        }

        return adapters.Any(a => string.Equals(a.Status, "Up", StringComparison.OrdinalIgnoreCase))
            ? "VPN Tunnel"
            : "None";
    }

    private static bool IsLikelyVpnOrTunnel(NetworkInterface ni)
    {
        if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback)
        {
            return false;
        }

        if (ni.NetworkInterfaceType is NetworkInterfaceType.Tunnel or NetworkInterfaceType.Ppp)
        {
            if (ni.Description.Contains("Teredo", StringComparison.OrdinalIgnoreCase)
                || ni.Description.Contains("6to4", StringComparison.OrdinalIgnoreCase)
                || ni.Description.Contains("isatap", StringComparison.OrdinalIgnoreCase))
            {
                return ni.OperationalStatus == OperationalStatus.Up;
            }
            return true;
        }

        return ProviderPatterns.Any(p =>
            ni.Name.Contains(p.Keyword, StringComparison.OrdinalIgnoreCase) ||
            ni.Description.Contains(p.Keyword, StringComparison.OrdinalIgnoreCase));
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
