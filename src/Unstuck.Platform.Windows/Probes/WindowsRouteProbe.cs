using System.Diagnostics;
using System.Net.NetworkInformation;
using Unstuck.Core.Interfaces;

namespace Unstuck.Platform.Windows.Probes;

/// <summary>
/// Performs an optional, bounded TTL-based route trace.
/// </summary>
public sealed class WindowsRouteProbe : IRouteProbe
{
    private const string TargetIp = "1.1.1.1";

    public async Task<RouteCheckResult> TraceRouteAsync(
        int maxHops,
        TimeSpan hopTimeout,
        CancellationToken cancellationToken = default)
    {
        var hops = new List<RouteHopResult>(maxHops);
        var timeoutMs = (int)Math.Clamp(hopTimeout.TotalMilliseconds, 400, 3000);
        var buffer = new byte[32];
        var completed = false;

        using var ping = new Ping();
        for (var ttl = 1; ttl <= maxHops; ttl++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var options = new PingOptions(ttl, dontFragment: true);
            var sw = Stopwatch.StartNew();

            try
            {
                var reply = await ping.SendPingAsync(TargetIp, timeoutMs, buffer, options).WaitAsync(cancellationToken);
                sw.Stop();

                if (reply.Status == IPStatus.Success)
                {
                    hops.Add(new RouteHopResult(ttl, reply.Address?.ToString(), sw.Elapsed.TotalMilliseconds, false));
                    completed = true;
                    break;
                }

                if (reply.Status == IPStatus.TtlExpired)
                {
                    hops.Add(new RouteHopResult(ttl, reply.Address?.ToString(), sw.Elapsed.TotalMilliseconds, false));
                }
                else
                {
                    hops.Add(new RouteHopResult(ttl, null, null, true));
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                hops.Add(new RouteHopResult(ttl, null, null, true));
            }
        }

        return new RouteCheckResult(TargetIp, completed, hops);
    }
}
