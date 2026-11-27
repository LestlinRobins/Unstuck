using System.Diagnostics;
using System.Security.Authentication;
using Unstuck.Core.Interfaces;

namespace Unstuck.Platform.Windows.Probes;

public sealed class WindowsHttpsProbe : IHttpsProbe
{
    private static readonly Uri[] Targets =
    [
        new("https://www.microsoft.com"),
        new("https://cloudflare.com")
    ];

    public async Task<HttpsCheckResult> CheckHttpsAsync(
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        string? lastError = null;
        var tlsError = false;

        using var client = new HttpClient { Timeout = timeout };

        foreach (var target in Targets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sw = Stopwatch.StartNew();
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Head, target);
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                sw.Stop();
                return new HttpsCheckResult(true, sw.Elapsed.TotalMilliseconds, false, null);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (HttpRequestException ex) when (ex.InnerException is AuthenticationException)
            {
                tlsError = true;
                lastError = ex.InnerException.Message;
            }
            catch (Exception ex)
            {
                lastError = ex.Message;
            }
        }

        return new HttpsCheckResult(false, null, tlsError, lastError ?? "HTTPS check failed");
    }
}
