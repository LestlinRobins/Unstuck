namespace Unstuck.Core.Interfaces;

public enum SpeedTestPhase
{
    Idle,
    Latency,
    Download,
    Upload,
    Completed,
    Cancelled,
    Failed
}

public sealed record SpeedTestProgress(
    SpeedTestPhase Phase,
    double ProgressPercent,
    double? CurrentMbps,
    double? LatencyMs,
    string StatusMessage);

public sealed record SpeedTestResult(
    bool Succeeded,
    double? LatencyMs,
    double? JitterMs,
    double? DownloadMbps,
    double? UploadMbps,
    string ServerLabel,
    DateTimeOffset CompletedAt,
    string? ErrorMessage = null);

public interface ISpeedTestService
{
    Task<SpeedTestResult> RunSpeedTestAsync(
        IProgress<SpeedTestProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
