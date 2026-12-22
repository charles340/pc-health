using PcHealth.Core.Readings;

namespace PcHealth.Core.Rules;

/// <summary>Decides whether the internet connection and DNS work.</summary>
public static class NetworkRule
{
    public const string Name = "Internet and DNS";
    public static readonly TimeSpan SlowLookup = TimeSpan.FromSeconds(1);

    public static CheckResult Judge(NetworkReading network)
    {
        if (!network.InternetReached && !network.NameResolved)
        {
            return new CheckResult(Name, CheckStatus.Problem, "No connection",
                "The PC couldn't reach the internet or look up a website name.",
                "Check that Wi-Fi is turned on or the network cable is plugged in. If other devices are offline too, restart the router. If only this PC is affected, tell IT support.");
        }

        if (!network.NameResolved)
        {
            return new CheckResult(Name, CheckStatus.Problem, "Website names can't be looked up",
                "The PC is connected, but DNS didn't answer. DNS is the service that turns a website name into an address, so without it websites won't open.",
                "Restart the router. If that doesn't help, ask IT support to check the DNS settings on this PC.");
        }

        if (!network.InternetReached)
        {
            return new CheckResult(Name, CheckStatus.Warning, "The test servers didn't answer",
                "A website name was looked up, but none of the test servers answered. Some office networks block these tests, so the connection may still work.",
                "Try opening a website. If it opens, nothing needs doing. If it doesn't, tell IT support.");
        }

        string time = Format.ShortTime(network.LookupTime);
        if (network.LookupTime > SlowLookup)
        {
            return new CheckResult(Name, CheckStatus.Warning, $"DNS lookup is slow ({time})",
                "The PC is online, but looking up a website name took a long time. Pages will be slow to start loading.",
                "Restart the router. If lookups stay slow, ask IT support to check the DNS settings.");
        }

        return new CheckResult(Name, CheckStatus.Ok, $"Connected (name lookup took {time})",
            "The PC reached the internet and looked up a website name.",
            "Nothing to do.");
    }
}
