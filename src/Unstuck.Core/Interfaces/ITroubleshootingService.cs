using Unstuck.Core.Models;

namespace Unstuck.Core.Interfaces;

public sealed record TroubleshootingExecutionResult(
    bool Succeeded,
    string Message,
    bool ShouldReRunDiagnostics);

public interface ITroubleshootingService
{
    Task<TroubleshootingExecutionResult> ExecuteActionAsync(
        TroubleshootingAction action,
        CancellationToken cancellationToken = default);
}
