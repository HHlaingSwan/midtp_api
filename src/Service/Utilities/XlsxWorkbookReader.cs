using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Idtp.Service.Utilities;

internal sealed record XlsxSheetData(
    string Name,
    IReadOnlyList<string> RawHeaders,
    IReadOnlyList<string> NormalizedHeaders,
    IReadOnlyList<XlsxRowData> Rows);

internal sealed class XlsxRowData(
    int RowNumber,
    IReadOnlyList<string> NormalizedHeaders,
    IReadOnlyList<string> Cells)
{
    public int RowNumber { get; } = RowNumber;

    public string GetFirst(params string[] keys)
    {
        foreach (var key in keys)
        {
            var norm = XlsxWorkbookReader.NormalizeHeader(key);
            for (var i = 0; i < NormalizedHeaders.Count && i < Cells.Count; i++)
            {
                if (NormalizedHeaders[i] == norm && !string.IsNullOrWhiteSpace(Cells[i]))
                {
                    return Cells[i].Trim();
                }
            }
        }

        return string.Empty;
    }

    public IReadOnlyList<string> GetAll(params string[] keys)
    {
        var result = new List<string>();
        foreach (var key in keys)
        {
            var norm = XlsxWorkbookReader.NormalizeHeader(key);
            for (var i = 0; i < NormalizedHeaders.Count && i < Cells.Count; i++)
            {
                if (NormalizedHeaders[i] == norm && !string.IsNullOrWhiteSpace(Cells[i]))
                {
                    result.Add(Cells[i].Trim());
                }
            }
        }

        return result;
    }

    public bool IsCompletelyEmpty => Cells.All(string.IsNullOrWhiteSpace);
}

internal static partial class XlsxWorkbookReader
{
    private static readonly XNamespace MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PkgRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";

    [GeneratedRegex(@"^='?(?<sheet>[^'!]+)'?!(?<col>[A-Z]+)(?<row>\d+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CrossSheetRefRegex();

    public static IReadOnlyList<XlsxSheetData> ReadWorkbook(Stream xlsxStream)
    {
        using var archive = new ZipArchive(xlsxStream, ZipArchiveMode.Read, leaveOpen: true);

        var sharedStrings = ReadSharedStrings(archive);
        var sheetEntries = ReadSheetEntries(archive);

        // First pass: raw cell grids per sheet (1-indexed rows, 0-indexed cols)
        var rawGrids = new Dictionary<string, List<(int RowNumber, List<string> Cells, List<string?> Formulas)>>(StringComparer.OrdinalIgnoreCase);

        foreach (var (sheetName, entryPath) in sheetEntries)
        {
            var entry = archive.GetEntry(entryPath) ?? archive.Entries.FirstOrDefault(e =>
                string.Equals(e.FullName.TrimStart('/'), entryPath.TrimStart('/'), StringComparison.OrdinalIgnoreCase));
            if (entry is null) continue;

            using var entryStream = entry.Open();
            var doc = XDocument.Load(entryStream);
            var rows = new List<(int RowNumber, List<string> Cells, List<string?> Formulas)>();

            var sheetData = doc.Root?.Element(MainNs + "sheetData");
            if (sheetData is not null)
            {
                var nextRowNum = 1;
                foreach (var rowEl in sheetData.Elements(MainNs + "row"))
                {
                    var rowNumAttr = rowEl.Attribute("r")?.Value;
                    var rowNum = int.TryParse(rowNumAttr, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedRow)
                        ? parsedRow
                        : nextRowNum;
                    nextRowNum = rowNum + 1;

                    var cells = new List<string>();
                    var formulas = new List<string?>();
                    var nextColIdx = 0;

                    foreach (var cellEl in rowEl.Elements(MainNs + "c"))
                    {
                        var cellRef = cellEl.Attribute("r")?.Value;
                        var colIdx = ParseColumnIndex(cellRef, nextColIdx);
                        nextColIdx = colIdx + 1;

                        while (cells.Count <= colIdx)
                        {
                            cells.Add(string.Empty);
                            formulas.Add(null);
                        }

                        var formulaText = cellEl.Element(MainNs + "f")?.Value;
                        var valueText = ReadCellValue(cellEl, sharedStrings);
                        cells[colIdx] = valueText;
                        formulas[colIdx] = formulaText;
                    }

                    rows.Add((rowNum, cells, formulas));
                }
            }

            rawGrids[sheetName] = rows;
        }

        // Second pass: resolve simple cross-sheet header formulas when cached value is blank (e.g. ='Property Field Dictionary'!A2)
        var sheets = new List<XlsxSheetData>();
        foreach (var (sheetName, _) in sheetEntries)
        {
            if (!rawGrids.TryGetValue(sheetName, out var grid) || grid.Count == 0)
            {
                continue;
            }

            foreach (var row in grid)
            {
                for (var c = 0; c < row.Cells.Count; c++)
                {
                    if (!string.IsNullOrWhiteSpace(row.Cells[c]) || string.IsNullOrWhiteSpace(row.Formulas[c]))
                    {
                        continue;
                    }

                    var match = CrossSheetRefRegex().Match("=" + row.Formulas[c]!.TrimStart('='));
                    if (!match.Success) continue;

                    var targetSheet = match.Groups["sheet"].Value;
                    var targetCol = ColumnLettersToIndex(match.Groups["col"].Value);
                    if (!int.TryParse(match.Groups["row"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var targetRowNum))
                    {
                        continue;
                    }

                    if (rawGrids.TryGetValue(targetSheet, out var targetGrid))
                    {
                        var targetRow = targetGrid.FirstOrDefault(r => r.RowNumber == targetRowNum);
                        if (targetRow.Cells is not null && targetCol >= 0 && targetCol < targetRow.Cells.Count)
                        {
                            row.Cells[c] = targetRow.Cells[targetCol];
                        }
                    }
                }
            }

            var headerRow = grid[0];
            var rawHeaders = headerRow.Cells.Select(h => h?.Trim() ?? string.Empty).ToArray();
            var normHeaders = rawHeaders.Select(NormalizeHeader).ToArray();

            var dataRows = new List<XlsxRowData>();
            for (var r = 1; r < grid.Count; r++)
            {
                var rowTuple = grid[r];
                var rowObj = new XlsxRowData(rowTuple.RowNumber, normHeaders, rowTuple.Cells);
                if (!rowObj.IsCompletelyEmpty)
                {
                    dataRows.Add(rowObj);
                }
            }

            sheets.Add(new XlsxSheetData(sheetName, rawHeaders, normHeaders, dataRows));
        }

        return sheets;
    }

    public static string NormalizeHeader(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var cleaned = raw.Trim().TrimEnd('*').Trim().ToLowerInvariant();
        var sb = new StringBuilder(cleaned.Length);
        var prevUnderscore = false;
        foreach (var ch in cleaned)
        {
            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(ch);
                prevUnderscore = false;
            }
            else if (!prevUnderscore && sb.Length > 0)
            {
                sb.Append('_');
                prevUnderscore = true;
            }
        }

        return sb.ToString().Trim('_');
    }

    private static List<string> ReadSharedStrings(ZipArchive archive)
    {
        var list = new List<string>();
        var entry = archive.GetEntry("xl/sharedStrings.xml")
            ?? archive.Entries.FirstOrDefault(e => string.Equals(e.FullName, "xl/sharedStrings.xml", StringComparison.OrdinalIgnoreCase));
        if (entry is null) return list;

        using var stream = entry.Open();
        var doc = XDocument.Load(stream);
        if (doc.Root is null) return list;

        foreach (var si in doc.Root.Elements(MainNs + "si"))
        {
            var sb = new StringBuilder();
            foreach (var t in si.Descendants(MainNs + "t"))
            {
                sb.Append(t.Value);
            }
            list.Add(sb.ToString());
        }

        return list;
    }

    private static List<(string Name, string EntryPath)> ReadSheetEntries(ZipArchive archive)
    {
        var result = new List<(string Name, string EntryPath)>();
        var wbEntry = archive.GetEntry("xl/workbook.xml")
            ?? archive.Entries.FirstOrDefault(e => string.Equals(e.FullName, "xl/workbook.xml", StringComparison.OrdinalIgnoreCase));
        if (wbEntry is null) return result;

        var relsMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var relsEntry = archive.GetEntry("xl/_rels/workbook.xml.rels")
            ?? archive.Entries.FirstOrDefault(e => string.Equals(e.FullName, "xl/_rels/workbook.xml.rels", StringComparison.OrdinalIgnoreCase));
        if (relsEntry is not null)
        {
            using var relStream = relsEntry.Open();
            var relDoc = XDocument.Load(relStream);
            if (relDoc.Root is not null)
            {
                foreach (var rel in relDoc.Root.Elements(PkgRelNs + "Relationship"))
                {
                    var id = rel.Attribute("Id")?.Value;
                    var target = rel.Attribute("Target")?.Value;
                    if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(target))
                    {
                        var normalizedTarget = target.StartsWith('/')
                            ? target.TrimStart('/')
                            : target.StartsWith("xl/", StringComparison.OrdinalIgnoreCase)
                                ? target
                                : $"xl/{target.TrimStart('/')}";
                        relsMap[id] = normalizedTarget;
                    }
                }
            }
        }

        using var wbStream = wbEntry.Open();
        var wbDoc = XDocument.Load(wbStream);
        var sheetsEl = wbDoc.Root?.Element(MainNs + "sheets");
        if (sheetsEl is null) return result;

        var idx = 1;
        foreach (var sheetEl in sheetsEl.Elements(MainNs + "sheet"))
        {
            var name = sheetEl.Attribute("name")?.Value ?? $"Sheet{idx}";
            var relId = sheetEl.Attribute(RelNs + "id")?.Value;
            var path = relId is not null && relsMap.TryGetValue(relId, out var mapped)
                ? mapped
                : $"xl/worksheets/sheet{idx}.xml";
            result.Add((name, path));
            idx++;
        }

        return result;
    }

    private static string ReadCellValue(XElement cellEl, List<string> sharedStrings)
    {
        var type = cellEl.Attribute("t")?.Value;
        if (string.Equals(type, "inlineStr", StringComparison.OrdinalIgnoreCase))
        {
            var isEl = cellEl.Element(MainNs + "is");
            if (isEl is null) return string.Empty;
            var sb = new StringBuilder();
            foreach (var t in isEl.Descendants(MainNs + "t"))
            {
                sb.Append(t.Value);
            }
            return sb.ToString();
        }

        var v = cellEl.Element(MainNs + "v")?.Value;
        if (string.IsNullOrEmpty(v)) return string.Empty;

        if (string.Equals(type, "s", StringComparison.OrdinalIgnoreCase))
        {
            return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var idx) &&
                   idx >= 0 && idx < sharedStrings.Count
                ? sharedStrings[idx]
                : string.Empty;
        }

        if (string.Equals(type, "e", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        return v;
    }

    private static int ParseColumnIndex(string? cellRef, int fallbackIndex)
    {
        if (string.IsNullOrWhiteSpace(cellRef)) return fallbackIndex;
        var len = 0;
        while (len < cellRef.Length && char.IsLetter(cellRef[len]))
        {
            len++;
        }

        return len == 0 ? fallbackIndex : ColumnLettersToIndex(cellRef[..len]);
    }

    private static int ColumnLettersToIndex(string letters)
    {
        var col = 0;
        foreach (var ch in letters)
        {
            var upper = char.ToUpperInvariant(ch);
            if (upper is < 'A' or > 'Z') continue;
            col = (col * 26) + (upper - 'A' + 1);
        }

        return Math.Max(0, col - 1);
    }
}
