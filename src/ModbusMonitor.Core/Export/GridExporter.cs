using System.Globalization;
using System.Text;

namespace ModbusMonitor.Core.Export;

/// <summary>
/// Snapshot export of a poll document register grid (CSV or printable HTML).
/// </summary>
public static class GridExporter
{
    public sealed record Row(int Address, string Name, string Value, string Format);

    public static string ToCsv(IEnumerable<Row> rows, string? title = null)
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(title))
        {
            sb.AppendLine($"# {title}");
        }

        sb.AppendLine("Address,Name,Value,Format");
        foreach (var row in rows)
        {
            sb.Append(Escape(row.Address.ToString(CultureInfo.InvariantCulture))).Append(',');
            sb.Append(Escape(row.Name)).Append(',');
            sb.Append(Escape(row.Value)).Append(',');
            sb.AppendLine(Escape(row.Format));
        }

        return sb.ToString();
    }

    public static string ToHtml(IEnumerable<Row> rows, string title)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html><head><meta charset=\"utf-8\"/>");
        sb.Append("<title>").Append(Html(title)).AppendLine("</title>");
        sb.AppendLine("<style>");
        sb.AppendLine("body{font-family:Segoe UI,Arial,sans-serif;margin:24px;color:#222}");
        sb.AppendLine("h1{font-size:18px;margin:0 0 12px}");
        sb.AppendLine("table{border-collapse:collapse;width:100%;font-size:13px}");
        sb.AppendLine("th,td{border:1px solid #ccc;padding:4px 8px;text-align:left}");
        sb.AppendLine("th{background:#f0f0f0}");
        sb.AppendLine("@media print{body{margin:12px}}");
        sb.AppendLine("</style></head><body>");
        sb.Append("<h1>").Append(Html(title)).AppendLine("</h1>");
        sb.AppendLine("<table><thead><tr><th>Address</th><th>Name</th><th>Value</th><th>Format</th></tr></thead><tbody>");
        foreach (var row in rows)
        {
            sb.Append("<tr><td>").Append(row.Address.ToString(CultureInfo.InvariantCulture))
                .Append("</td><td>").Append(Html(row.Name))
                .Append("</td><td>").Append(Html(row.Value))
                .Append("</td><td>").Append(Html(row.Format))
                .AppendLine("</td></tr>");
        }

        sb.AppendLine("</tbody></table>");
        sb.AppendLine("<script>window.onload=function(){window.print();}</script>");
        sb.AppendLine("</body></html>");
        return sb.ToString();
    }

    private static string Escape(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
        {
            return '"' + value.Replace("\"", "\"\"") + '"';
        }

        return value;
    }

    private static string Html(string value) =>
        value.Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal);
}
