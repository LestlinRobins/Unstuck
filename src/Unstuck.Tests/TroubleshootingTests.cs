using Unstuck.Core.Models;
using Unstuck.Platform.Windows.Troubleshooting;
using Xunit;

namespace Unstuck.Tests;

public class TroubleshootingTests
{
    [Fact]
    public async Task Unknown_Action_Is_Rejected_Safely()
    {
        // WindowsTroubleshootingService only executes allowlisted action IDs
        var action = new TroubleshootingAction
        {
            Id = "action-arbitrary-shell; calc.exe",
            Title = "Invalid",
            Description = "Should be rejected",
            WhatItDoes = "Nothing",
            Kind = TroubleshootingActionKind.AppAction
        };

        var service = new WindowsTroubleshootingService();
        var result = await service.ExecuteActionAsync(action);

        Assert.False(result.Succeeded);
        Assert.False(result.ShouldReRunDiagnostics);
    }
}
