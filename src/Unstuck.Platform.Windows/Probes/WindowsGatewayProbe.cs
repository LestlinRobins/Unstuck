using System.Net.NetworkInformation;
using Unstuck.Core.Interfaces;

namespace Unstuck.Platform.Windows.Probes;

public sealed class WindowsGatewayProbe : IGatewayProbe
{
    public async Task<GatewayCheckResult> CheckGatewayAsync(
        string gatewayIp,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        const int probeCount = 3;
        var sent = 0;
        var received = 0;
        var rtts = new List<long>(probeCount);
        string? lastError = null;

        using var ping = new Ping();
        var timeoutMs = (int)Math.Clamp(timeout.TotalMilliseconds, 500, 10000);

        for (var i = 0; i < probeCount; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            sent++;

            try
            {
                var reply = await ping.SendPingAsync(gatewayIp, timeoutMs).WaitAsync(cancellationToken);
                if (reply.Status == IPStatus.Success)
                {
                    received++;
                    rtts.Add(reply.RoundtripTime);
                }
                else
                {
                    lastError = reply.Status.ToString();
                }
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

        return new GatewayCheckResult(
            Reachable: received > 0,
            Sent: sent,
            Received: received,
            AverageLatencyMs: rtts.Count > 0 ? rtts.Average() : null,
            ErrorMessage: received > 0 ? null : lastError ?? "Timed out");
    }
}
