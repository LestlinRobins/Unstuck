using System.Diagnostics;
using Unstuck.Core.Interfaces;
using Unstuck.Core.Models;

namespace Unstuck.Platform.Windows.Troubleshooting;

/// <summary>
/// Safely executes allowlisted, reversible Windows troubleshooting actions.
/// Never constructs commands from untrusted input.
/// </summary>
public sealed class WindowsTroubleshootingService : ITroubleshootingService
{
    public async Task<TroubleshootingExecutionResult> ExecuteActionAsync(
        TroubleshootingAction action,
        CancellationToken cancellationToken = default)
    {
        return action.Id switch
        {
            "action-flush-dns" => await RunSafeProcessAsync(
                "ipconfig.exe",
                "/flushdns",
                "Local DNS resolver cache cleared.",
                shouldReTest: true,
                cancellationToken),

            "action-renew-dhcp" => await RunSafeProcessAsync(
                "ipconfig.exe",
                "/renew",
                "Requested a fresh DHCP IP configuration from your router.",
                shouldReTest: true,
                cancellationToken),

            "action-open-portal" => LaunchUri(
                "http://www.msftconnecttest.com/redirect",
                "Opened the network sign-in page in your default browser. Complete sign-in, then check your connection again."),

            "action-check-physical" => LaunchUri(
                "ms-settings:network",
                "Opened Windows Network & Internet settings."),

            "action-restart-router" or "action-check-modem-vpn" => new TroubleshootingExecutionResult(
                Succeeded: true,
                Message: action.Description,
                ShouldReRunDiagnostics: false),

            _ => new TroubleshootingExecutionResult(
                Succeeded: false,
                Message: "This action cannot be run automatically by Unstuck.",
                ShouldReRunDiagnostics: false)
        };
    }

    private static async Task<TroubleshootingExecutionResult> RunSafeProcessAsync(
        string fileName,
        string arguments,
        string successMessage,
        bool shouldReTest,
        CancellationToken cancellationToken)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }
            };

            process.Start();
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));
            await process.WaitForExitAsync(timeoutCts.Token);

            if (process.ExitCode == 0)
            {
                return new TroubleshootingExecutionResult(true, successMessage, shouldReTest);
            }

            var err = await process.StandardError.ReadToEndAsync(cancellationToken);
            return new TroubleshootingExecutionResult(
                false,
                string.IsNullOrWhiteSpace(err) ? $"Command exited with code {process.ExitCode}." : err.Trim(),
                false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new TroubleshootingExecutionResult(false, ex.Message, false);
        }
    }

    private static TroubleshootingExecutionResult LaunchUri(string uri, string message)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = uri,
                UseShellExecute = true
            });
            return new TroubleshootingExecutionResult(true, message, false);
        }
        catch (Exception ex)
        {
            return new TroubleshootingExecutionResult(false, $"Could not open {uri}: {ex.Message}", false);
        }
    }
}
