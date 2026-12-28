using System.Globalization;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Portfolio.Payments;

public sealed class SpreadsheetException(string message) : Exception(message);

public sealed record Cell(string? Text, decimal? Number, string? Formula)
{
    public static readonly Cell Empty = new(null, null, null);
}

public sealed record Sheet(string Name, IReadOnlyDictionary<(int Column, int Row), Cell> Cells)
{
    public Cell At(int column, int row) => Cells.TryGetValue((column, row), out var cell) ? cell : Cell.Empty;
}

public static partial class Spreadsheet
{
    private const long MaxEntryBytes = 5 * 1024 * 1024;

    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Relations = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Package = "http://schemas.openxmlformats.org/package/2006/relationships";

    public static IReadOnlyList<Sheet> Read(Stream stream)
    {
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        var shared = archive.GetEntry("xl/sharedStrings.xml") is null
            ? []
            : Load(archive, "xl/sharedStrings.xml").Root!.Elements(Main + "si").Select(TextOf).ToList();
        var targets = Load(archive, "xl/_rels/workbook.xml.rels").Root!
            .Elements(Package + "Relationship")
            .ToDictionary(x => (string)x.Attribute("Id")!, x => ((string)x.Attribute("Target")!).TrimStart('/'));

        return Load(archive, "xl/workbook.xml").Root!
            .Descendants(Main + "sheet")
            .Select(sheet =>
            {
                var target = targets[(string)sheet.Attribute(Relations + "id")!];
                var path = target.StartsWith("xl/", StringComparison.Ordinal) ? target : $"xl/{target}";
                return new Sheet((string)sheet.Attribute("name")!, Cells(Load(archive, path), shared));
            })
            .ToList();
    }

    public static (int Column, int Row)? Address(string reference)
    {
        var match = AddressPattern().Match(reference);
        if (!match.Success)
        {
            return null;
        }

        var column = match.Groups[1].Value.Aggregate(0, (sum, letter) => sum * 26 + (letter - 'A' + 1));
        return (column, int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
    }

    private static Dictionary<(int Column, int Row), Cell> Cells(XDocument sheet, List<string> shared)
    {
        var cells = new Dictionary<(int Column, int Row), Cell>();
        foreach (var element in sheet.Descendants(Main + "c"))
        {
            if (Address((string?)element.Attribute("r") ?? string.Empty) is not { } address)
            {
                continue;
            }

            var type = (string?)element.Attribute("t");
            var raw = (string?)element.Element(Main + "v");
            var formula = (string?)element.Element(Main + "f");
            string? text = null;
            decimal? number = null;

            if (type == "s" && int.TryParse(raw, out var index) && index >= 0 && index < shared.Count)
            {
                text = shared[index];
            }
            else if (type == "inlineStr")
            {
                text = TextOf(element);
            }
            else if (type == "str")
            {
                text = raw;
            }
            else if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && Math.Abs(value) < 1e12)
            {
                number = Math.Round((decimal)value, 2);
            }

            cells[address] = new Cell(text?.Trim(), number, string.IsNullOrEmpty(formula) ? null : formula);
        }

        return cells;
    }

    private static string TextOf(XElement element) => string.Concat(element.Descendants(Main + "t").Select(x => x.Value));

    private static XDocument Load(ZipArchive archive, string path)
    {
        var entry = archive.GetEntry(path) ?? throw new SpreadsheetException("To nie jest plik Excel (.xlsx).");
        if (entry.Length > MaxEntryBytes)
        {
            throw new SpreadsheetException("Plik jest za duży.");
        }

        using var content = entry.Open();
        return XDocument.Load(content);
    }

    [GeneratedRegex(@"^\$?([A-Z]{1,3})\$?([0-9]{1,6})$")]
    private static partial Regex AddressPattern();
}
