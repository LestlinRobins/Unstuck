using System.Diagnostics;
using Unstuck.Core.Interfaces;

namespace Unstuck.Platform.Windows.Probes;

/// <summary>
/// Measures bounded latency, download, and upload throughput against Cloudflare's public edge.
/// </summary>
public sealed class WindowsSpeedTestService : ISpeedTestService
{
    private const string ServerLabel = "Cloudflare Edge (speed.cloudflare.com)";
    private const string LatencyUrl = "https://speed.cloudflare.com/__down?bytes=0";
    private const string DownloadUrl = "https://speed.cloudflare.com/__down?bytes=10000000"; // 10 MB
    private const string UploadUrl = "https://speed.cloudflare.com/__up";
    private const int UploadBytes = 4_000_000; // 4 MB

    public async Task<SpeedTestResult> RunSpeedTestAsync(
        IProgress<SpeedTestProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

        try
        {
            // 1. Latency & Jitter (5 small probes)
            progress?.Report(new SpeedTestProgress(SpeedTestPhase.Latency, 5, null, null, "Measuring latency…"));
            var rtts = new List<double>(5);
            for (var i = 0; i < 5; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var sw = Stopwatch.StartNew();
                using var resp = await client.GetAsync(LatencyUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                resp.EnsureSuccessStatusCode();
                sw.Stop();
                rtts.Add(sw.Elapsed.TotalMilliseconds);
                progress?.Report(new SpeedTestProgress(SpeedTestPhase.Latency, 5 + (i + 1) * 3, null, rtts.Average(), $"Measuring latency ({i + 1}/5)…"));
            }

            var avgLatency = rtts.Average();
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

            // 2. Download (10 MB streamed)
            progress?.Report(new SpeedTestProgress(SpeedTestPhase.Download, 22, null, avgLatency, "Testing download speed…"));
            var dlSw = Stopwatch.StartNew();
            long totalRead = 0;
            using (var dlResp = await client.GetAsync(DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
            {
                dlResp.EnsureSuccessStatusCode();
                await using var stream = await dlResp.Content.ReadAsStreamAsync(cancellationToken);
                var buffer = new byte[65536];
                int read;
                while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    totalRead += read;
                    var elapsedSec = Math.Max(dlSw.Elapsed.TotalSeconds, 0.05);
                    var currentMbps = (totalRead * 8.0) / (elapsedSec * 1_000_000.0);
                    var pct = 22.0 + Math.Min(totalRead / 10_000_000.0, 1.0) * 43.0;
                    progress?.Report(new SpeedTestProgress(SpeedTestPhase.Download, pct, currentMbps, avgLatency, $"Testing download speed ({currentMbps:F1} Mbps)…"));
                }
            }
            dlSw.Stop();
            var downloadMbps = (totalRead * 8.0) / (Math.Max(dlSw.Elapsed.TotalSeconds, 0.05) * 1_000_000.0);

            // 3. Upload (4 MB bounded)
            progress?.Report(new SpeedTestProgress(SpeedTestPhase.Upload, 68, null, avgLatency, "Testing upload speed…"));
            var payload = new byte[UploadBytes];
            using var content = new ByteArrayContent(payload);
            var ulSw = Stopwatch.StartNew();
            using var ulResp = await client.PostAsync(UploadUrl, content, cancellationToken);
            ulResp.EnsureSuccessStatusCode();
            ulSw.Stop();
            var uploadMbps = (UploadBytes * 8.0) / (Math.Max(ulSw.Elapsed.TotalSeconds, 0.05) * 1_000_000.0);

            progress?.Report(new SpeedTestProgress(SpeedTestPhase.Completed, 100, uploadMbps, avgLatency, "Speed test complete."));

            return new SpeedTestResult(
                Succeeded: true,
                LatencyMs: avgLatency,
                JitterMs: jitter,
                DownloadMbps: downloadMbps,
                UploadMbps: uploadMbps,
                ServerLabel: ServerLabel,
                CompletedAt: DateTimeOffset.Now);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new SpeedTestResult(
                Succeeded: false,
                LatencyMs: null,
                JitterMs: null,
                DownloadMbps: null,
                UploadMbps: null,
                ServerLabel: ServerLabel,
                CompletedAt: DateTimeOffset.Now,
                ErrorMessage: ex.Message);
        }
    }
}
