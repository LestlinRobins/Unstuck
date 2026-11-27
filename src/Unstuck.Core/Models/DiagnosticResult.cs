namespace Unstuck.Core.Models;

public sealed class TroubleshootingAction
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string WhatItDoes { get; init; }
    public TroubleshootingActionKind Kind { get; init; }
    public bool IsReversible { get; init; } = true;
    public bool RequiresConfirmation { get; init; }
}

public sealed class DiagnosticResult
{
    public required string DiagnosticId { get; init; }
    public required string Name { get; init; }
    public ConnectionLayer Layer { get; init; }
    public DiagnosticStatus Status { get; init; }
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; init; }
    public TimeSpan Duration => CompletedAt.HasValue ? CompletedAt.Value - StartedAt : TimeSpan.Zero;
    public string Summary { get; init; } = string.Empty;
    public string Details { get; init; } = string.Empty;
    public string TechnicalDetails { get; init; } = string.Empty;
    public string? FailureReason { get; init; }
    public DiagnosticConfidence Confidence { get; init; } = DiagnosticConfidence.High;
    public IReadOnlyList<string> Evidence { get; init; } = [];
    public IReadOnlyList<TroubleshootingAction> SuggestedActions { get; init; } = [];
}
