namespace PcHealth.Core.Readings;

/// <summary>What happened when the PC tried to use the internet.</summary>
/// <param name="InternetReached">A public test server answered.</param>
/// <param name="NameResolved">DNS turned a website name into an address.</param>
/// <param name="LookupTime">How long the DNS lookup took, or how long it was tried for.</param>
public sealed record NetworkReading(bool InternetReached, bool NameResolved, TimeSpan LookupTime);
