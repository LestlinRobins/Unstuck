using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Unstuck.Core.Interfaces;

namespace Unstuck.Platform.Windows.Probes;

public sealed class WindowsInternetProbe : IInternetProbe
{
    private static readonly IPAddress[] DirectTestIps =
    [
        IPAddress.Parse("1.1.1.1"),
        IPAddress.Parse("8.8.8.8")
    ];

    public async Task<InternetCheckResult> CheckInternetAsync(
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        var (ipOk, latencyMs, ipError) = await CheckDirectTcpAsync(timeout, cancellationToken);
        if (!ipOk)
        {
            return new InternetCheckResult(false, null, false, null, ipError);
        }

        var (portalDetected, portalLocation) = await CheckCaptivePortalAsync(timeout, cancellationToken);
        return new InternetCheckResult(true, latencyMs, portalDetected, portalLocation, null);
    }

    private static async Task<(bool Ok, double? LatencyMs, string? Error)> CheckDirectTcpAsync(
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        string? lastError = null;
        foreach (var ip in DirectTestIps)
        {
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            linkedCts.CancelAfter(timeout);

            var sw = Stopwatch.StartNew();
            try
            {
                using var socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                await socket.ConnectAsync(new IPEndPoint(ip, 443), linkedCts.Token);
                sw.Stop();
                return (true, sw.Elapsed.TotalMilliseconds, null);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                lastError = "Connection timed out";
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastError = ex.Message;
            }
        }

        return (false, null, lastError);
    }

    private static async Task<(bool Detected, string? Location)> CheckCaptivePortalAsync(
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        try
        {
            using var handler = new HttpClientHandler { AllowAutoRedirect = false };
            using var client = new HttpClient(handler) { Timeout = timeout };
            using var response = await client.GetAsync("http://www.msftconnecttest.com/connecttest.txt", cancellationToken);

            var status = (int)response.StatusCode;
            if (status is >= 300 and < 400)
            {
                return (true, response.Headers.Location?.ToString());
            }

            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!string.Equals(body.Trim(), "Microsoft Connect Test", StringComparison.Ordinal))
                {
                    return (true, "Unexpected HTTP portal response");
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            // Ignore captive portal probe errors when direct IP already succeeded
        }

        return (false, null);
    }
}
