using PcHealth.Core.Readings;
using PcHealth.Core.Windows;

namespace PcHealth.Tests;

/// <summary>
/// These hand the reader made-up attempts, so they show how it combines the
/// answers without touching the network.
/// </summary>
public sealed class NetworkReaderTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan LookupTime = TimeSpan.FromMilliseconds(20);

    private static Task<(bool Resolved, TimeSpan Time)> Resolves(CancellationToken cancel) =>
        Task.FromResult((true, LookupTime));

    private static Task<bool> Answers(CancellationToken cancel) => Task.FromResult(true);

    private static Task<bool> Fails(CancellationToken cancel) => Task.FromResult(false);

    private static Task<NetworkReading> Read(
        params Func<CancellationToken, Task<bool>>[] attempts) =>
        NetworkReader.ReadAsync(Resolves, attempts, Limit, CancellationToken.None);

    [Fact]
    public async Task One_answer_is_enough()
    {
        var reading = await Read(Fails, Answers, Fails);
        Assert.Equal(new NetworkReading(true, true, LookupTime), reading);
    }

    [Fact]
    public async Task No_answer_from_any_attempt_means_the_internet_was_not_reached()
    {
        var reading = await Read(Fails, Fails);
        Assert.False(reading.InternetReached);
        Assert.True(reading.NameResolved);
    }

    [Fact]
    public async Task The_reading_does_not_wait_for_attempts_that_are_still_going()
    {
        // Stands in for a ping on a network that drops pings: it ignores the
        // request to stop and never comes back by itself.
        var straggler = new TaskCompletionSource<bool>();
        try
        {
            var reading = await Read(_ => straggler.Task, Answers).WaitAsync(TimeSpan.FromSeconds(2));
            Assert.True(reading.InternetReached);
        }
        finally
        {
            straggler.SetResult(false);
        }
    }

    [Fact]
    public async Task Attempts_that_are_still_going_are_told_to_stop()
    {
        var stopped = new TaskCompletionSource();
        Task<bool> Waits(CancellationToken cancel)
        {
            cancel.Register(stopped.SetResult);
            return new TaskCompletionSource<bool>().Task;
        }

        await Read(Waits, Answers);

        await stopped.Task.WaitAsync(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task A_failed_lookup_is_reported_next_to_a_reached_server()
    {
        var slow = TimeSpan.FromSeconds(3);
        var reading = await NetworkReader.ReadAsync(
            _ => Task.FromResult((false, slow)), [Answers], Limit, CancellationToken.None);

        Assert.Equal(new NetworkReading(true, false, slow), reading);
    }

    [Fact]
    public async Task Attempts_that_never_answer_end_at_the_time_limit()
    {
        static async Task<bool> WaitsUntilStopped(CancellationToken cancel)
        {
            try
            {
                await Task.Delay(Timeout.Infinite, cancel);
            }
            catch (OperationCanceledException)
            {
            }
            return false;
        }

        var reading = await NetworkReader
            .ReadAsync(Resolves, [WaitsUntilStopped], TimeSpan.FromMilliseconds(100), CancellationToken.None)
            .WaitAsync(TimeSpan.FromSeconds(2));

        Assert.False(reading.InternetReached);
    }
}
