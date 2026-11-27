using System.Diagnostics;
using System.Net;
using Unstuck.Core.Interfaces;

namespace Unstuck.Platform.Windows.Probes;

public sealed class WindowsDnsProbe : IDnsProbe
{
    public async Task<DnsCheckResult> CheckDnsAsync(
        IReadOnlyList<string> domains,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        var results = new List<DnsDomainResult>(domains.Count);

        foreach (var domain in domains)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            linkedCts.CancelAfter(timeout);

            var sw = Stopwatch.StartNew();
            try
            {
                var addresses = await Dns.GetHostAddressesAsync(domain, linkedCts.Token);
                sw.Stop();
                results.Add(new DnsDomainResult(domain, addresses.Length > 0, sw.Elapsed.TotalMilliseconds, addresses.Length, null));
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                sw.Stop();
                results.Add(new DnsDomainResult(domain, false, sw.Elapsed.TotalMilliseconds, 0, "Timed out"));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                sw.Stop();
                results.Add(new DnsDomainResult(domain, false, sw.Elapsed.TotalMilliseconds, 0, ex.Message));
            }
        }

        return new DnsCheckResult(results);
    }
}
