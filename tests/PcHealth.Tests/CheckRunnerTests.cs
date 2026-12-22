using PcHealth.Core;
using PcHealth.Core.Checks;

namespace PcHealth.Tests;

public sealed class CheckRunnerTests
{
    [Fact]
    public async Task Every_check_gives_one_result()
    {
        var results = await new CheckRunner(new FakePc()).RunAsync();
        Assert.Equal(HealthChecks.All.Select(c => c.Name), results.Select(r => r.Name));
    }

    [Fact]
    public async Task A_healthy_pc_passes_every_check()
    {
        var results = await new CheckRunner(new FakePc()).RunAsync();
        Assert.All(results, result => Assert.Equal(CheckStatus.Ok, result.Status));
    }

    [Fact]
    public async Task The_caller_is_not_blocked_while_a_check_is_still_running()
    {
        using var release = new ManualResetEventSlim();
        var slow = HealthCheck.From("Slow", _ =>
        {
            release.Wait(TimeSpan.FromSeconds(10));
            return Results.With("Slow", CheckStatus.Ok);
        });

        // If the check ran on this thread, RunAsync would only return after the wait.
        var running = new CheckRunner(new FakePc(), [slow]).RunAsync();
        Assert.False(running.IsCompleted);

        release.Set();
        Assert.Single(await running);
    }
}
