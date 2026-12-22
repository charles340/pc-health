using PcHealth.Core.Readings;

namespace PcHealth.Core.Rules;

/// <summary>Decides whether the disks have enough free space.</summary>
public static class DiskSpaceRule
{
    public const string Name = "Free disk space";
    public const int WarningBelowPercent = 20;
    public const int ProblemBelowPercent = 10;

    public static CheckResult Judge(IReadOnlyList<DriveReading> drives)
    {
        if (drives.Count == 0)
            return CheckResult.CouldNotCheck(Name, "Windows didn't list any built-in disks.");

        // The fullest disk decides the result.
        var fullest = drives.MinBy(d => d.FreePercent)!;
        var status = StatusFor(fullest.FreePercent);

        return new CheckResult(Name, status, Describe(fullest), Explain(status), Advise(status, fullest.Name))
        {
            Details = drives.Count > 1 ? drives.Select(Describe).ToArray() : [],
        };
    }

    public static CheckStatus StatusFor(int freePercent)
    {
        if (freePercent < ProblemBelowPercent)
            return CheckStatus.Problem;
        if (freePercent < WarningBelowPercent)
            return CheckStatus.Warning;
        return CheckStatus.Ok;
    }

    private static string Describe(DriveReading drive) =>
        $"{drive.Name} {drive.FreePercent}% free ({Format.Size(drive.FreeBytes)} of {Format.Size(drive.TotalBytes)})";

    private static string Explain(CheckStatus status) => status switch
    {
        CheckStatus.Problem =>
            "A disk is almost full. Windows needs free space for updates and temporary files, and programs may fail to save your work.",
        CheckStatus.Warning =>
            "A disk is getting full. Windows slows down and updates can fail when a disk runs out of space.",
        _ => $"Every disk has at least {WarningBelowPercent}% of its space free.",
    };

    private static string Advise(CheckStatus status, string drive) => status switch
    {
        CheckStatus.Problem =>
            $"Free up space on {drive} today. Empty the Recycle Bin, uninstall programs you don't use and move large files to another disk. Settings > System > Storage shows what takes up the space.",
        CheckStatus.Warning =>
            $"Empty the Recycle Bin and delete files you no longer need on {drive}. Settings > System > Storage shows what takes up the space.",
        _ => "Nothing to do.",
    };
}
