using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Unstuck.Core.Interfaces;

namespace Unstuck.App.ViewModels;

public sealed partial class SpeedTestViewModel : ObservableObject
{
    private readonly ISpeedTestService _speedTestService;
    private CancellationTokenSource? _cts;

    [ObservableProperty]
    private bool _isRunning;

    [ObservableProperty]
    private double _progressPercent;

    [ObservableProperty]
    private string _statusMessage = "Ready to measure download, upload, and latency.";

    [ObservableProperty]
    private string _primaryButtonText = "Start speed test";

    [ObservableProperty]
    private string _downloadMbpsDisplay = "—";

    [ObservableProperty]
    private string _uploadMbpsDisplay = "—";

    [ObservableProperty]
    private string _latencyDisplay = "—";

    [ObservableProperty]
    private string _jitterDisplay = "Jitter: —";

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private bool _hasError;

    [ObservableProperty]
    private double _gaugeMbps;

    [ObservableProperty]
    private string _gaugePhaseLabel = "Mbps";

    public SpeedTestViewModel(ISpeedTestService speedTestService)
    {
        _speedTestService = speedTestService;
    }

    partial void OnErrorMessageChanged(string? value)
    {
        HasError = !string.IsNullOrWhiteSpace(value);
    }

    [RelayCommand]
    private async Task StartOrCancelAsync()
    {
        if (IsRunning)
        {
            _cts?.Cancel();
            return;
        }

        _cts = new CancellationTokenSource();
        IsRunning = true;
        PrimaryButtonText = "Cancel test";
        ErrorMessage = null;
        ProgressPercent = 2;
        DownloadMbpsDisplay = "—";
        UploadMbpsDisplay = "—";
        LatencyDisplay = "—";
        JitterDisplay = "Jitter: —";
        GaugeMbps = 0;
        GaugePhaseLabel = "Latency";
        StatusMessage = "Starting speed test…";

        var progress = new Progress<SpeedTestProgress>(p =>
        {
            ProgressPercent = p.ProgressPercent;
            StatusMessage = p.StatusMessage;

            if (p.LatencyMs.HasValue)
            {
                LatencyDisplay = $"{p.LatencyMs.Value:F0} ms";
            }

            if (p.Phase == SpeedTestPhase.Download && p.CurrentMbps.HasValue)
            {
                DownloadMbpsDisplay = $"{p.CurrentMbps.Value:F1} Mbps";
                GaugeMbps = p.CurrentMbps.Value;
                GaugePhaseLabel = "Download Mbps";
            }
            else if (p.Phase == SpeedTestPhase.Upload && p.CurrentMbps.HasValue)
            {
                UploadMbpsDisplay = $"{p.CurrentMbps.Value:F1} Mbps";
                GaugeMbps = p.CurrentMbps.Value;
                GaugePhaseLabel = "Upload Mbps";
            }
        });

        try
        {
            var result = await _speedTestService.RunSpeedTestAsync(progress, _cts.Token);
            if (result.Succeeded)
            {
                DownloadMbpsDisplay = result.DownloadMbps.HasValue ? $"{result.DownloadMbps.Value:F1} Mbps" : "—";
                UploadMbpsDisplay = result.UploadMbps.HasValue ? $"{result.UploadMbps.Value:F1} Mbps" : "—";
                LatencyDisplay = result.LatencyMs.HasValue ? $"{result.LatencyMs.Value:F0} ms" : "—";
                JitterDisplay = result.JitterMs.HasValue ? $"Jitter: {result.JitterMs.Value:F1} ms" : "Jitter: —";
                GaugeMbps = result.DownloadMbps ?? 0;
                GaugePhaseLabel = "Download Mbps";
                StatusMessage = $"Completed against {result.ServerLabel}.";
            }
            else
            {
                ErrorMessage = result.ErrorMessage ?? "Speed test failed.";
                StatusMessage = "Speed test could not complete.";
            }
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Speed test cancelled.";
        }
        finally
        {
            IsRunning = false;
            PrimaryButtonText = "Run again";
            _cts?.Dispose();
            _cts = null;
        }
    }
}
