using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using PcHealth.Core.Readings;

namespace PcHealth.Core.Windows;

/// <summary>
/// Tries the internet connection in two ways at once: it looks up a website
/// name, and it tries to reach two public servers. Nothing about this PC is
/// sent: a ping carries no data of ours, and the connections are closed as
/// soon as they open.
/// </summary>
internal static class NetworkReader
{
    /// <summary>Everything stops after this long, so a dead connection can't hang the app.</summary>
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(3);

    private const string NameToLookUp = "www.microsoft.com";
    private const int HttpsPort = 443;

    // The public DNS servers of Cloudflare and Google. Both answer pings and
    // accept connections on port 443.
    private static readonly IPAddress[] TestServers = [new([1, 1, 1, 1]), new([8, 8, 8, 8])];

    public static Task<NetworkReading> ReadAsync(CancellationToken cancel)
    {
        // Some networks block ping, so each server is also tried with a
        // plain connection. One answer from any of the four is enough.
        var attempts = new List<Func<CancellationToken, Task<bool>>>();
        foreach (var server in TestServers)
        {
            attempts.Add(token => PingAsync(server, token));
            attempts.Add(token => ConnectAsync(server, token));
        }
        return ReadAsync(LookUpAsync, attempts, Limit, cancel);
    }

    /// <summary>
    /// The same check with the lookup and the attempts handed in, so a test
    /// can use attempts that answer, fail or never come back.
    /// </summary>
    internal static async Task<NetworkReading> ReadAsync(
        Func<CancellationToken, Task<(bool Resolved, TimeSpan Time)>> lookUp,
        IReadOnlyList<Func<CancellationToken, Task<bool>>> attempts,
        TimeSpan timeLimit,
        CancellationToken cancel)
    {
        var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(timeLimit);

        var lookup = lookUp(limit.Token);
        var started = attempts.Select(attempt => attempt(limit.Token)).ToArray();

        try
        {
            bool reached = await FirstSuccessAsync([.. started]);
            var (resolved, lookupTime) = await lookup;

            cancel.ThrowIfCancellationRequested();
            return new NetworkReading(reached, resolved, lookupTime);
        }
        finally
        {
            // Tell the attempts that are still waiting to stop, but don't
            // wait for them: a ping that gets no answer only ends at its own
            // time limit. The token source is disposed once the last one has
            // ended, and reading Exception there keeps a late failure from
            // going unobserved.
            limit.Cancel();
            _ = Task.WhenAll([.. started, lookup]).ContinueWith(
                ended =>
                {
                    _ = ended.Exception;
                    limit.Dispose();
                },
                TaskScheduler.Default);
        }
    }

    private static async Task<(bool Resolved, TimeSpan Time)> LookUpAsync(CancellationToken cancel)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            var addresses = await Dns.GetHostAddressesAsync(NameToLookUp, cancel);
            return (addresses.Length > 0, watch.Elapsed);
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException)
        {
            return (false, watch.Elapsed);
        }
    }

    private static async Task<bool> PingAsync(IPAddress server, CancellationToken cancel)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(server, Limit, cancellationToken: cancel);
            return reply.Status == IPStatus.Success;
        }
        catch (Exception ex) when (ex is PingException or SocketException or OperationCanceledException)
        {
            return false;
        }
    }

    private static async Task<bool> ConnectAsync(IPAddress server, CancellationToken cancel)
    {
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(server, HttpsPort, cancel);
            return client.Connected;
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException)
        {
            return false;
        }
    }

    /// <summary>True as soon as one attempt succeeds, false when all have failed.</summary>
    private static async Task<bool> FirstSuccessAsync(List<Task<bool>> attempts)
    {
        while (attempts.Count > 0)
        {
            var finished = await Task.WhenAny(attempts);
            if (await finished)
                return true;
            attempts.Remove(finished);
        }
        return false;
    }
}
