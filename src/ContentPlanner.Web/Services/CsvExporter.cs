using System.Text;
using ContentPlanner.Web.Models;

namespace ContentPlanner.Web.Services;

/// <summary>Exports a content plan as CSV that opens cleanly in Excel or Google Sheets.</summary>
public static class CsvExporter
{
    public static string Export(IEnumerable<Post> posts)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Date,Time,Platform,Title,Status,Caption,Hashtags,Visual brief");
        foreach (var p in posts.OrderBy(p => p.ScheduledFor))
        {
            sb.AppendLine(string.Join(",",
                p.ScheduledFor.ToString("yyyy-MM-dd"),
                p.ScheduledFor.ToString("HH:mm"),
                p.Platform.ToString(),
                Escape(p.Title),
                StatusInfo.Label(p.Status),
                Escape(p.Caption),
                Escape(p.Hashtags),
                Escape(p.VisualBrief)));
        }
        return sb.ToString();
    }

    /// <summary>
    /// RFC 4180 quoting, plus a guard against CSV formula injection: a cell that starts with
    /// = + - or @ would run as a formula in Excel, so it gets a leading apostrophe.
    /// </summary>
    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if ("=+-@".Contains(value[0])) value = "'" + value;
        var needsQuotes = value.IndexOfAny([',', '"', '\n', '\r']) >= 0 || value != value.Trim();
        return needsQuotes ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }
}
