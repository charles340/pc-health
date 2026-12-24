using PcHealth.Core;
using PcHealth.Core.Checks;
using PcHealth.Core.Rules;

namespace PcHealth.Tests;

public sealed class CheckRunnerTests
{
    private static HealthCheck Failing(Exception error) =>
        HealthCheck.From("Broken", _ => throw error);

    private static async Task<CheckResult> RunOne(HealthCheck check, TimeSpan? timeLimit = null) =>
        Assert.Single(await new CheckRunner(new FakePc(), [check], timeLimit).RunAsync());

    [Fact]
    public async Task Every_check_gives_one_result()
    {
        var results = await new CheckRunner(new FakePc()).RunAsync();
        Assert.Equal(HealthChecks.All.Select(c => c.Name), results.Select(r => r.Name));
    }

    [Fact]
    public void The_runner_names_its_checks_in_the_declared_order()
    {
        HealthCheck[] checks =
        [
            HealthCheck.From("One", _ => Results.With("One", CheckStatus.Ok)),
            HealthCheck.From("Two", _ => Results.With("Two", CheckStatus.Ok)),
        ];

        Assert.Equal(["One", "Two"], new CheckRunner(new FakePc(), checks).CheckNames);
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

    [Fact]
    public async Task One_failed_check_does_not_stop_the_others()
    {
        var pc = new FakePc { Memory = () => throw new InvalidOperationException("boom") };

        var results = await new CheckRunner(pc).RunAsync();

        Assert.Equal(HealthChecks.All.Count, results.Count);
        var memory = Assert.Single(results, r => r.Status == CheckStatus.CouldNotCheck);
        Assert.Equal(MemoryRule.Name, memory.Name);
        Assert.All(results.Where(r => r != memory), r => Assert.Equal(CheckStatus.Ok, r.Status));
    }

    [Fact]
    public async Task A_reader_can_say_why_a_check_is_unavailable()
    {
        var result = await RunOne(Failing(new CheckUnavailableException("This PC has no disks that report their health.")));
        Assert.Equal(CheckStatus.CouldNotCheck, result.Status);
        Assert.Equal("Couldn't check", result.Value);
        Assert.Equal("This PC has no disks that report their health.", result.Explanation);
    }

    [Fact]
    public async Task Refused_access_is_explained()
    {
        var result = await RunOne(Failing(new UnauthorizedAccessException()));
        Assert.Contains("Windows refused access", result.Explanation);
    }

    [Fact]
    public async Task An_unsupported_check_is_explained()
    {
        var result = await RunOne(Failing(new PlatformNotSupportedException()));
        Assert.Equal("This PC doesn't support this check.", result.Explanation);
    }

    [Fact]
    public async Task An_unexpected_error_shows_its_kind_but_never_its_message()
    {
        // Error messages can hold paths and user names, and the explanation goes into the report.
        var result = await RunOne(Failing(new IOException(@"Could not read C:\Users\maria\secret.txt")));
        Assert.Contains("IOException", result.Explanation);
        Assert.DoesNotContain("maria", result.Explanation);
        Assert.DoesNotContain("secret.txt", result.Explanation);
    }

    [Fact]
    public async Task A_check_that_takes_too_long_is_given_up_on()
    {
        using var release = new ManualResetEventSlim();
        var stuck = HealthCheck.From("Stuck", _ =>
        {
            release.Wait(TimeSpan.FromSeconds(10));
            return Results.With("Stuck", CheckStatus.Ok);
        });

        var result = await RunOne(stuck, timeLimit: TimeSpan.FromMilliseconds(100));
        release.Set();

        Assert.Equal(CheckStatus.CouldNotCheck, result.Status);
        Assert.Equal("The check took too long, so the app stopped waiting for it.", result.Explanation);
    }

    [Fact]
    public async Task Cancelling_stops_the_run_instead_of_reporting_failed_checks()
    {
        using var cancel = new CancellationTokenSource();
        var waiting = new HealthCheck("Waiting", async (_, token) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(10), token);
            return Results.With("Waiting", CheckStatus.Ok);
        });

        var running = new CheckRunner(new FakePc(), [waiting]).RunAsync(cancel: cancel.Token);
        cancel.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running);
    }

    [Fact]
    public async Task Results_come_back_with_the_problems_first()
    {
        HealthCheck[] checks =
        [
            HealthCheck.From("Fine", _ => Results.With("Fine", CheckStatus.Ok)),
            Failing(new PlatformNotSupportedException()),
            HealthCheck.From("Worn", _ => Results.With("Worn", CheckStatus.Warning)),
            HealthCheck.From("Full", _ => Results.With("Full", CheckStatus.Problem)),
        ];

        var results = await new CheckRunner(new FakePc(), checks).RunAsync();

        Assert.Equal(["Full", "Worn", "Broken", "Fine"], results.Select(r => r.Name));
    }

    [Fact]
    public async Task Each_result_is_reported_once_as_its_check_finishes()
    {
        var reported = new Collected();

        var results = await new CheckRunner(new FakePc()).RunAsync(reported);

        Assert.Equal(results.Select(r => r.Name).Order(), reported.Items.Select(r => r.Name).Order());
    }

    [Fact]
    public async Task A_failed_check_is_reported_too()
    {
        var reported = new Collected();

        await new CheckRunner(new FakePc(), [Failing(new InvalidOperationException())]).RunAsync(reported);

        Assert.Equal(CheckStatus.CouldNotCheck, Assert.Single(reported.Items).Status);
    }

    /// <summary>Collects reports on the reporting thread. Progress&lt;T&gt; would hand them over later.</summary>
    private sealed class Collected : IProgress<CheckResult>
    {
        private readonly List<CheckResult> _items = [];

        public IReadOnlyList<CheckResult> Items
        {
            get
            {
                lock (_items)
                    return _items.ToArray();
            }
        }

        public void Report(CheckResult value)
        {
            lock (_items)
                _items.Add(value);
        }
    }
}