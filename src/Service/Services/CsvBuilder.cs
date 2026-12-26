using System.Text;

namespace Idtp.Service.Services;

public static class CsvBuilder
{
    public static byte[] Build(
        IReadOnlyList<string> headers,
        IEnumerable<IReadOnlyList<string?>> rows)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(rows);

        var sb = new StringBuilder();
        AppendRow(sb, headers);

        foreach (var row in rows)
        {
            AppendRow(sb, row);
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public static string EscapeCell(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        // Prevent spreadsheet formula injection (=, +, -, @, tab, CR)
        var sanitized = value[0] is '=' or '+' or '-' or '@' or '\t' or '\r'
            ? $"'{value}"
            : value;

        if (sanitized.AsSpan().IndexOfAny([',', '"', '\r', '\n']) >= 0)
        {
            return $"\"{sanitized.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
        }

        return sanitized;
    }

    private static void AppendRow(StringBuilder sb, IReadOnlyList<string?> cells)
    {
        for (var i = 0; i < cells.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(',');
            }
            sb.Append(EscapeCell(cells[i]));
        }
        sb.Append("\r\n");
    }
}
