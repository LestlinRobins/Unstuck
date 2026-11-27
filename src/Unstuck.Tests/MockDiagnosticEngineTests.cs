using Unstuck.Core.Interfaces;
using Unstuck.Core.Mocks;
using Unstuck.Core.Models;
using Xunit;

namespace Unstuck.Tests;

public class MockDiagnosticEngineTests
{
    [Theory]
    [InlineData(SimulatedScenario.Healthy, ConnectionOverallState.Connected)]
    [InlineData(SimulatedScenario.DnsFailure, ConnectionOverallState.LimitedConnection)]
    [InlineData(SimulatedScenario.GatewayUnreachable, ConnectionOverallState.NoInternet)]
    [InlineData(SimulatedScenario.CaptivePortal, ConnectionOverallState.LimitedConnection)]
    [InlineData(SimulatedScenario.UnstableWifi, ConnectionOverallState.Unstable)]
    public async Task RunDiagnosticsAsync_ReturnsExpectedSimulatedState(
        SimulatedScenario scenario,
        ConnectionOverallState expectedState)
    {
        var engine = new MockDiagnosticEngine();
        var updates = new List<DiagnosticProgressUpdate>();
        var progress = new Progress<DiagnosticProgressUpdate>(u => updates.Add(u));

        var session = await engine.RunDiagnosticsAsync(scenario, progress);

        Assert.True(engine.IsSimulated);
        Assert.True(session.IsSimulated);
        Assert.True(session.Snapshot.IsSimulated);
        Assert.Equal(expectedState, session.OverallState);
        Assert.Equal(6, session.Results.Count);
        Assert.NotEmpty(session.Headline);
    }

    [Fact]
    public async Task RunDiagnosticsAsync_RespectsCancellation()
    {
        var engine = new MockDiagnosticEngine();
        using var cts = new CancellationTokenSource();
        cts.CancelAfter(50);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            engine.RunDiagnosticsAsync(SimulatedScenario.Healthy, null, cts.Token));
    }
}
