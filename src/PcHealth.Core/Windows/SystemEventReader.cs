using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using PcHealth.Core.Checks;
using PcHealth.Core.Readings;

namespace PcHealth.Core.Windows;

/// <summary>
/// Reads critical events from the Windows System log, the one Event Viewer
/// shows under Windows Logs. A normal user account is allowed to read it.
/// </summary>
internal static class SystemEventReader
{
    private const string LogName = "System";
    private const int CriticalLevel = 1;
    private const int MostRead = 200;
    private const string MicrosoftPrefix = "Microsoft-Windows-";

    public static IReadOnlyList<CriticalEvent> Read(TimeSpan period)
    {
        // Windows does the filtering, so only matching events are handed over.
        long milliseconds = (long)period.TotalMilliseconds;
        string filter = string.Create(CultureInfo.InvariantCulture,
            $"*[System[Level={CriticalLevel} and TimeCreated[timediff(@SystemTime) <= {milliseconds}]]]");

        var events = new List<CriticalEvent>();
        try
        {
            var query = new EventLogQuery(LogName, PathType.LogName, filter) { ReverseDirection = true };
            using var reader = new EventLogReader(query);
            while (events.Count < MostRead && reader.ReadEvent() is { } record)
            {
                using (record)
                {
                    // Only these three fields are taken. The message stays unread.
                    events.Add(new CriticalEvent(
                        ShortSource(record.ProviderName),
                        record.Id,
                        record.TimeCreated ?? DateTime.Now));
                }
            }
        }
        catch (UnauthorizedAccessException error)
        {
            throw new CheckUnavailableException("Windows refused access to the System event log.", error);
        }
        catch (EventLogException error)
        {
            throw new CheckUnavailableException("The System event log couldn't be read.", error);
        }
        return events;
    }

    /// <summary>Event Viewer shows "Kernel-Power" for "Microsoft-Windows-Kernel-Power", so do the same.</summary>
    private static string ShortSource(string? provider)
    {
        if (string.IsNullOrWhiteSpace(provider))
            return "Unknown source";
        return provider.StartsWith(MicrosoftPrefix, StringComparison.OrdinalIgnoreCase)
            ? provider[MicrosoftPrefix.Length..]
            : provider;
    }
}
