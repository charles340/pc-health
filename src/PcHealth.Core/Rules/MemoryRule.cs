using PcHealth.Core.Readings;

namespace PcHealth.Core.Rules;

/// <summary>Decides whether too much memory is in use.</summary>
public static class MemoryRule
{
    public const string Name = "Memory in use";
    public const int WarningAbovePercent = 80;
    public const int ProblemAbovePercent = 90;

    public static CheckResult Judge(MemoryReading memory)
    {
        if (memory.TotalBytes <= 0)
            return CheckResult.CouldNotCheck(Name, "Windows didn't report how much memory this PC has.");

        var status = StatusFor(memory.UsedPercent);
        string value = $"{memory.UsedPercent}% in use ({Format.Size(memory.UsedBytes)} of {Format.Size(memory.TotalBytes)})";
        return new CheckResult(Name, status, value, Explain(status), Advise(status));
    }

    public static CheckStatus StatusFor(int usedPercent)
    {
        if (usedPercent > ProblemAbovePercent)
            return CheckStatus.Problem;
        if (usedPercent > WarningAbovePercent)
            return CheckStatus.Warning;
        return CheckStatus.Ok;
    }

    private static string Explain(CheckStatus status) => status switch
    {
        CheckStatus.Problem =>
            "Almost all of the memory is in use. Windows copes by moving data to the disk, and that makes everything slow.",
        CheckStatus.Warning =>
            "Most of the memory is in use. The PC may feel slow when you switch between programs.",
        _ => "The programs that are open have enough memory.",
    };

    private static string Advise(CheckStatus status) => status switch
    {
        CheckStatus.Problem =>
            "Close programs and browser tabs you aren't using, or restart the PC. If memory is this full during normal work, tell IT support: the PC may need more memory.",
        CheckStatus.Warning =>
            "Close programs and browser tabs you aren't using. Task Manager (Ctrl+Shift+Esc) shows which programs use the most memory.",
        _ => "Nothing to do.",
    };
}
