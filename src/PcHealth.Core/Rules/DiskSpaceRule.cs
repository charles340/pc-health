using PcHealth.Core.Readings;

namespace PcHealth.Core.Rules;

/// <summary>Decides whether the disks have enough free space.</summary>
public static class DiskSpaceRule
{
    public const string Name = "Free disk space";
    public const int WarningBelowPercent = 20;
    public const int ProblemBelowPercent = 10;

    /// <summary>
    /// A disk smaller than this only counts when Windows runs from it.
    /// Recovery partitions are small and full on purpose, and there is
    /// nothing on them a person could delete.
    /// </summary>
    public const long SmallestCountedBytes = 32L * 1024 * 1024 * 1024;

    public static CheckResult Judge(IReadOnlyList<DriveReading> drives)
    {
        if (drives.Count == 0)
            return CheckResult.CouldNotCheck(Name, "Windows didn't list any disks with a drive letter.");

        var counted = drives.Where(Counts).ToArray();
        if (counted.Length == 0)
        {
            return CheckResult.CouldNotCheck(Name,
                $"Windows listed only disks smaller than {SmallestCounted}, such as recovery partitions, and not the Windows drive.");
        }

        // The fullest disk decides the status. The Windows drive is the one
        // named when it has that status too, because a full Windows drive is
        // the one that slows the PC down.
        var fullest = counted.MinBy(d => d.FreePercent)!;
        var status = StatusFor(fullest.FreePercent);
        var windows = counted.FirstOrDefault(d => d.IsWindowsDrive);
        var named = windows is not null && StatusFor(windows.FreePercent) == status ? windows : fullest;
        bool someLeftOut = counted.Length < drives.Count;

        return new CheckResult(Name, status, Describe(named), Explain(status, named, someLeftOut), Advise(status, named))
        {
            Details = drives.Count > 1 ? drives.Select(Detail).ToArray() : [],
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

    private static string SmallestCounted => Format.Size(SmallestCountedBytes);

    private static bool Counts(DriveReading drive) =>
        drive.IsWindowsDrive || drive.TotalBytes >= SmallestCountedBytes;

    private static string Describe(DriveReading drive) =>
        $"{drive.Name} {drive.FreePercent}% free ({Format.SizeRoundedDown(drive.FreeBytes)} of {Format.Size(drive.TotalBytes)})";

    private static string Detail(DriveReading drive) => Counts(drive)
        ? Describe(drive)
        : $"{Describe(drive)}, not counted because it is smaller than {SmallestCounted}";

    private static string Explain(CheckStatus status, DriveReading named, bool someLeftOut) => status switch
    {
        CheckStatus.Problem when named.IsWindowsDrive =>
            "The Windows drive is almost full. Windows needs free space for updates and temporary files, and programs may fail to save your work.",
        CheckStatus.Problem =>
            "This disk is almost full. Windows runs from another disk, so the PC keeps working, but programs that save files to this disk may fail.",
        CheckStatus.Warning when named.IsWindowsDrive =>
            "The Windows drive is getting full. Windows slows down and updates can fail when it runs out of space.",
        CheckStatus.Warning =>
            "This disk is getting full. Windows runs from another disk, so only files saved to this disk are affected.",
        _ when someLeftOut =>
            $"Every disk that was counted has at least {WarningBelowPercent}% of its space free. Disks smaller than {SmallestCounted}, such as recovery partitions, are left out.",
        _ => $"Every disk has at least {WarningBelowPercent}% of its space free.",
    };

    private static string Advise(CheckStatus status, DriveReading named) => status switch
    {
        CheckStatus.Problem when named.IsWindowsDrive =>
            $"Free up space on {named.Name} today. Empty the Recycle Bin, uninstall programs you don't use and move large files to another disk. Settings > System > Storage shows what takes up the space.",
        CheckStatus.Problem =>
            $"Move or delete files on {named.Name} that you no longer need. If backups are saved to this disk, they stop when it is full, so tell IT support.",
        CheckStatus.Warning when named.IsWindowsDrive =>
            $"Empty the Recycle Bin and delete files you no longer need on {named.Name}. Settings > System > Storage shows what takes up the space.",
        CheckStatus.Warning =>
            $"Delete files on {named.Name} that you no longer need, or move them to another disk.",
        _ => "Nothing to do.",
    };
}
