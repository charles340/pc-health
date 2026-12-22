namespace PcHealth.Core.Readings;

/// <summary>
/// One critical event from the Windows System log. It holds only who wrote
/// the event, its number and when. The event's message is never read,
/// because messages can contain user names, file names and the PC's name.
/// </summary>
public sealed record CriticalEvent(string Source, int Id, DateTime Time);
