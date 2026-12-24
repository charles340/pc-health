using PcHealth.Core.Readings;

namespace PcHealth.Core.Rules;

/// <summary>Decides whether a disk is wearing out, going by what Windows reports.</summary>
public static class DiskHealthRule
{
    public const string Name = "Disk health";

    public static CheckResult Judge(IReadOnlyList<PhysicalDiskReading> disks)
    {
        if (disks.Count == 0)
            return CheckResult.CouldNotCheck(Name, "Windows didn't list any disks.");
        if (disks.All(d => d.Health == DiskHealth.Unknown))
            return CheckResult.CouldNotCheck(Name, "Windows doesn't report the health of the disks in this PC.");

        // The disk in the worst state decides the result.
        var worst = disks.FirstOrDefault(d => d.Health == DiskHealth.Unhealthy)
            ?? disks.FirstOrDefault(d => d.Health == DiskHealth.Warning);
        var status = worst?.Health switch
        {
            DiskHealth.Unhealthy => CheckStatus.Problem,
            DiskHealth.Warning => CheckStatus.Warning,
            _ => CheckStatus.Ok,
        };

        int notReported = disks.Count(d => d.Health == DiskHealth.Unknown);

        return new CheckResult(Name, status, Summarize(disks, worst, notReported), Explain(status, notReported), Advise(status))
        {
            Details = disks.Count > 1 ? disks.Select(d => $"{d.Model}: {Word(d.Health)}").ToArray() : [],
        };
    }

    private static string Summarize(IReadOnlyList<PhysicalDiskReading> disks, PhysicalDiskReading? worst, int notReported)
    {
        if (worst is not null)
        {
            return worst.Health == DiskHealth.Unhealthy
                ? $"{worst.Model}: Windows reports it unhealthy"
                : $"{worst.Model}: Windows reports a warning";
        }

        // A disk Windows says nothing about is not called healthy.
        if (notReported > 0)
            return $"{disks.Count - notReported} of {Format.Count(disks.Count, "disk")} healthy, {notReported} not reported";
        return disks.Count == 1 ? $"{disks[0].Model}: healthy" : $"All {disks.Count} disks are healthy";
    }

    private static string Word(DiskHealth health) => health switch
    {
        DiskHealth.Healthy => "healthy",
        DiskHealth.Warning => "warning",
        DiskHealth.Unhealthy => "unhealthy",
        _ => "not reported",
    };

    private static string Explain(CheckStatus status, int notReported) => status switch
    {
        CheckStatus.Problem =>
            "Windows reports a disk as unhealthy. It could stop working at any time, and the files on it would be lost.",
        CheckStatus.Warning =>
            "Windows reports a warning for a disk. It may be starting to wear out.",
        _ when notReported > 0 =>
            $"Windows reports no faults, but it gives no health at all for {Format.Count(notReported, "disk")}. The details show which.",
        _ => "Windows reports no faults on the disks.",
    };

    private static string Advise(CheckStatus status) => status switch
    {
        CheckStatus.Problem =>
            "Back up your files now and tell IT support today. The disk needs to be replaced.",
        CheckStatus.Warning =>
            "Make sure your files are backed up and tell IT support, so the disk can be tested or replaced before it fails.",
        _ => "Nothing to do.",
    };
}
