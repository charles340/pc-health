using System.Text;

namespace PcHealth.Core.Reports;

/// <summary>
/// The report as plain text, short enough to paste into a help desk ticket.
/// Results that need action get their explanation and advice. Results that
/// are OK get one line. Every result keeps its detail lines, so the text
/// shows all the facts about the PC that the saved HTML report holds. The
/// report page shows this text as the preview of what is passed on.
/// </summary>
public static class TextReport
{
    /// <summary>The most characters a Deskline ticket description or reply accepts.</summary>
    public const int TicketLimit = 5000;

    private const string NewLine = "\r\n";
    private const string CutNote = "[Shortened to fit. Save the HTML report for the rest.]";
    private const string NoDetailsNote = "[The detail lines are left out to fit. The saved HTML report has them.]";

    public static string Build(HealthReport report, int maxLength = TicketLimit)
    {
        // Try the full text first, then drop the detail lines and say so,
        // and only cut text off as a last resort.
        string text = Write(report, withDetails: true);
        if (text.Length <= maxLength)
            return text;

        text = Write(report, withDetails: false);
        if (text.Length <= maxLength)
            return text;

        string ending = NewLine + CutNote;
        return text[..Math.Max(0, maxLength - ending.Length)].TrimEnd() + ending;
    }

    private static string Write(HealthReport report, bool withDetails)
    {
        var summary = report.Summary;
        var text = new StringBuilder();
        text.Append("PC health report").Append(NewLine);
        if (report.TestModeNote is { } note)
            text.Append(note).Append(NewLine);
        text.Append("Created: ").Append(Format.Moment(report.CreatedAt)).Append(NewLine);
        text.Append("Windows: ").Append(report.WindowsVersion).Append(NewLine);
        text.Append("Result: ").Append(summary.Headline).Append(" (").Append(summary.Counts).Append(')').Append(NewLine);

        bool lastWasBlock = true;
        foreach (var result in report.Results)
        {
            bool block = result.Status != CheckStatus.Ok;
            // A blank line around each result that needs action. OK lines stay together.
            if (block || lastWasBlock)
                text.Append(NewLine);

            text.Append('[').Append(StatusWords.For(result.Status).ToUpperInvariant()).Append("] ")
                .Append(result.Name).Append(": ").Append(result.Value).Append(NewLine);
            if (block)
            {
                text.Append("What it means: ").Append(result.Explanation).Append(NewLine);
                text.Append("What to do: ").Append(result.Advice).Append(NewLine);
            }
            if (withDetails)
            {
                foreach (string detail in result.Details)
                    text.Append("- ").Append(detail).Append(NewLine);
            }
            lastWasBlock = block;
        }

        text.Append(NewLine);
        if (!withDetails && report.Results.Any(result => result.Details.Count > 0))
            text.Append(NoDetailsNote).Append(NewLine);
        text.Append(HealthReport.LeftOutNote).Append(NewLine);
        text.Append("Made with PC Health ").Append(report.AppVersion);
        return text.ToString();
    }
}
