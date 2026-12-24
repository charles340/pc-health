using System.Net;
using System.Text;

namespace PcHealth.Core.Reports;

/// <summary>
/// The report as one HTML file. The styles are inside the file and there
/// are no scripts, images or links, so it opens the same in any browser,
/// from an email attachment or a USB stick, and prints on paper.
/// </summary>
public static class HtmlReport
{
    // Browsers leave background colours out when they print, and white text
    // on a missing background can't be read. So on paper the status word is
    // dark text in a frame, and it doesn't depend on colour at all.
    private const string Styles = """
        body { margin: 0; background: #f3f3f3; color: #1b1b1b; font: 16px/1.5 "Segoe UI", system-ui, sans-serif; }
        main { max-width: 760px; margin: 0 auto; padding: 32px 20px 48px; }
        h1 { font-size: 28px; margin: 0 0 16px; }
        h2 { font-size: 19px; margin: 0; }
        h3 { font-size: 13px; margin: 14px 0 2px; color: #5c5c5c; }
        p { margin: 0; }
        ul { margin: 0; padding-left: 20px; }
        table { border-collapse: collapse; margin-bottom: 24px; }
        th { text-align: left; font-weight: 600; padding: 2px 20px 2px 0; vertical-align: top; white-space: nowrap; }
        td { padding: 2px 0; }
        section { background: #fff; border: 1px solid #d6d6d6; border-left-width: 6px; border-radius: 6px; padding: 16px 20px; margin-bottom: 12px; break-inside: avoid; }
        .value { color: #3b3b3b; }
        .badge { display: inline-block; font-size: 13px; font-weight: 600; color: #fff; border-radius: 4px; padding: 1px 8px; margin-right: 8px; vertical-align: 2px; }
        .problem { border-left-color: #c42b1c; } .problem .badge { background: #c42b1c; }
        .warning { border-left-color: #b86e00; } .warning .badge { background: #8f5600; }
        .ok { border-left-color: #0f7b0f; } .ok .badge { background: #0f7b0f; }
        .unknown { border-left-color: #6b6b6b; } .unknown .badge { background: #5c5c5c; }
        .test { background: #fff4ce; border: 2px solid #8f5600; border-radius: 6px; padding: 10px 14px; margin-bottom: 20px; font-weight: 600; }
        footer { margin-top: 24px; font-size: 14px; color: #5c5c5c; }
        @media print {
          body { background: #fff; } main { padding: 0; }
          .problem .badge, .warning .badge, .ok .badge, .unknown .badge { background: #fff; color: #1b1b1b; border: 1px solid #1b1b1b; }
        }
        """;

    public static string Build(HealthReport report)
    {
        var summary = report.Summary;
        string created = Format.Moment(report.CreatedAt);

        var html = new StringBuilder();
        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html lang=\"en\">");
        html.AppendLine("<head>");
        html.AppendLine("<meta charset=\"utf-8\">");
        html.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        string title = report.TestModeNote is null ? "PC health report" : "PC health report (test mode)";
        html.AppendLine($"<title>{title}, {Text(created)}</title>");
        html.AppendLine("<style>");
        html.AppendLine(Styles);
        html.AppendLine("</style>");
        html.AppendLine("</head>");
        html.AppendLine("<body>");
        html.AppendLine("<main>");
        html.AppendLine("<h1>PC health report</h1>");
        if (report.TestModeNote is { } note)
            html.AppendLine($"<p class=\"test\">{Text(note)}</p>");
        html.AppendLine("<table>");
        html.AppendLine($"<tr><th scope=\"row\">Created</th><td>{Text(created)}</td></tr>");
        html.AppendLine($"<tr><th scope=\"row\">Windows</th><td>{Text(report.WindowsVersion)}</td></tr>");
        html.AppendLine($"<tr><th scope=\"row\">Result</th><td>{Text(summary.Headline)} ({Text(summary.Counts)})</td></tr>");
        html.AppendLine("</table>");

        foreach (var result in report.Results)
            AppendResult(html, result);

        html.AppendLine("<footer>");
        html.AppendLine($"<p>{Text(HealthReport.LeftOutNote)}</p>");
        html.AppendLine($"<p>Made with PC Health {Text(report.AppVersion)}. The app only reads information and changed nothing on the PC.</p>");
        html.AppendLine("</footer>");
        html.AppendLine("</main>");
        html.AppendLine("</body>");
        html.AppendLine("</html>");
        return html.ToString();
    }

    private static void AppendResult(StringBuilder html, CheckResult result)
    {
        html.AppendLine($"<section class=\"{CssClass(result.Status)}\">");
        html.AppendLine($"<h2><span class=\"badge\">{Text(StatusWords.For(result.Status))}</span>{Text(result.Name)}</h2>");
        html.AppendLine($"<p class=\"value\">{Text(result.Value)}</p>");
        html.AppendLine("<h3>What it means</h3>");
        html.AppendLine($"<p>{Text(result.Explanation)}</p>");
        html.AppendLine("<h3>What to do</h3>");
        html.AppendLine($"<p>{Text(result.Advice)}</p>");
        if (result.Details.Count > 0)
        {
            html.AppendLine("<h3>Details</h3>");
            html.AppendLine("<ul>");
            foreach (string detail in result.Details)
                html.AppendLine($"<li>{Text(detail)}</li>");
            html.AppendLine("</ul>");
        }
        html.AppendLine("</section>");
    }

    private static string CssClass(CheckStatus status) => status switch
    {
        CheckStatus.Problem => "problem",
        CheckStatus.Warning => "warning",
        CheckStatus.Ok => "ok",
        _ => "unknown",
    };

    /// <summary>
    /// Makes text safe to put in the page. Disk models and event sources come
    /// from hardware and other software, so they can't be trusted to be plain.
    /// </summary>
    private static string Text(string value) => WebUtility.HtmlEncode(value);
}
