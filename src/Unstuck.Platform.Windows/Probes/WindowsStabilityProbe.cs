using System.Net.NetworkInformation;
using Unstuck.Core.Interfaces;

namespace Unstuck.Platform.Windows.Probes;

/// <summary>
/// Performs a bounded, non-aggressive packet loss and jitter measurement.
/// </summary>
public sealed class WindowsStabilityProbe : IStabilityProbe
{
    private const string TargetIp = "1.1.1.1";
    private const int SampleCount = 6;

    public async Task<StabilityCheckResult> CheckStabilityAsync(
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        var rtts = new List<double>(SampleCount);
        var sent = 0;
        var timeoutMs = (int)Math.Clamp(timeout.TotalMilliseconds, 500, 5000);

        using var ping = new Ping();
        for (var i = 0; i < SampleCount; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            sent++;

            try
            {
                var reply = await ping.SendPingAsync(TargetIp, timeoutMs).WaitAsync(cancellationToken);
                if (reply.Status == IPStatus.Success)
                {
                    rtts.Add(reply.RoundtripTime);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Count as lost probe
            }

            if (i < SampleCount - 1)
            {
                await Task.Delay(80, cancellationToken);
            }
        }

        var received = rtts.Count;
        var lossPercent = sent > 0 ? (double)(sent - received) / sent * 100.0 : 0.0;
        double? jitter = null;
        if (rtts.Count >= 2)
        {
            var diffs = new List<double>(rtts.Count - 1);
            for (var i = 1; i < rtts.Count; i++)
            {
                diffs.Add(Math.Abs(rtts[i] - rtts[i - 1]));
            }
            jitter = diffs.Average();
        }

        return new StabilityCheckResult(
            Sent: sent,
            Received: received,
            PacketLossPercent: lossPercent,
            MinLatencyMs: rtts.Count > 0 ? rtts.Min() : null,
            AverageLatencyMs: rtts.Count > 0 ? rtts.Average() : null,
            MaxLatencyMs: rtts.Count > 0 ? rtts.Max() : null,
            JitterMs: jitter,
            TargetHost: TargetIp);
    }
}
