using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace Portfolio.Hours;

public static class Export
{
    public static byte[] Excel(Workbook workbook, int year, int month)
    {
        using var stream = new MemoryStream();
        WriteXlsx(stream, Rows(workbook, year, month));
        return stream.ToArray();
    }

    public static byte[] Pdf(Workbook workbook, int year, int month)
    {
        using var stream = new MemoryStream();
        WritePdf(stream, Lines(workbook, year, month));
        return stream.ToArray();
    }

    public static List<string[]> Rows(Workbook workbook, int year, int month)
    {
        var stats = Reports.Month(workbook, year, month);
        return
        [
            ["Raport godzin pracy", Formats.MonthName(year, month)],
            ["Wyrobione", Formats.Duration(stats.Worked)],
            ["Odstępstwa", Formats.SignedDuration(stats.Deviation)],
            ["Bank miesiąca", Formats.SignedDuration(stats.Bank)],
            ["Odbiór", Formats.Duration(stats.TimeOff)],
            ["Netto", Formats.Money(stats.Net)],
            [],
            ["Data", "Dzień", "Typ", "Godziny", "Odstępstwo / bank", "Notatka", "Tickety", "Projekty"],
            .. workbook.Month(year, month).Select(Row),
            [],
            ["Klient", "Projekt", "Godziny", "Godziny dziesiętnie"],
            .. Reports.Projects(workbook, year, month).SelectMany(client => client.Projects).Select(project => new[]
            {
                project.Client, project.Project, Formats.Duration(project.Minutes), Formats.DecimalHours(project.Minutes),
            }),
        ];
    }

    public static List<string> Lines(Workbook workbook, int year, int month)
    {
        var rows = Rows(workbook, year, month);
        return rows.Select(row => string.Join(" | ", row.Where(cell => cell.Length > 0))).ToList();
    }

    private static string[] Row(DayRecord day) =>
    [
        day.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        day.Date.ToString("dddd", Formats.Polish),
        day.Kind switch
        {
            DayKind.TimeOff => "odbiór",
            DayKind.Free => Holidays.IsHoliday(day.Date) ? "święto" : "wolne",
            _ => "praca",
        },
        day.Kind switch
        {
            DayKind.Free => string.Empty,
            DayKind.TimeOff => Formats.Duration(day.TimeOffMinutes()),
            _ => day.TotalMinutes() is { } total ? Formats.Duration(total) : string.Empty,
        },
        day.Kind == DayKind.TimeOff
            ? $"-{Formats.Duration(day.TimeOffMinutes())}"
            : day.DeviationMinutes() is { } deviation ? Formats.SignedDuration(deviation) : string.Empty,
        day.Note,
        day.Tickets,
        day.Kind == DayKind.Work
            ? string.Join("; ", day.Projects.Select(entry => $"{entry.Client} / {entry.Project} {Formats.Duration(entry.Minutes ?? 0)}"))
            : string.Empty,
    ];

    private static void WriteXlsx(Stream stream, IReadOnlyList<string[]> rows)
    {
        using var archive = new ZipArchive(stream, ZipArchiveMode.Create, true);
        AddZipEntry(archive, "[Content_Types].xml", """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
              <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
              <Default Extension="xml" ContentType="application/xml"/>
              <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
              <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
              <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
            </Types>
            """);
        AddZipEntry(archive, "_rels/.rels", """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
              <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
            </Relationships>
            """);
        AddZipEntry(archive, "xl/_rels/workbook.xml.rels", """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
              <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
              <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
            </Relationships>
            """);
        AddZipEntry(archive, "xl/workbook.xml", """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
              <sheets>
                <sheet name="Raport" sheetId="1" r:id="rId1"/>
              </sheets>
            </workbook>
            """);
        AddZipEntry(archive, "xl/styles.xml", """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
              <fonts count="1"><font><sz val="11"/><name val="Calibri"/></font></fonts>
              <fills count="1"><fill><patternFill patternType="none"/></fill></fills>
              <borders count="1"><border/></borders>
              <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
              <cellXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/></cellXfs>
            </styleSheet>
            """);
        AddZipEntry(archive, "xl/worksheets/sheet1.xml", BuildWorksheetXml(rows));
    }

    private static string BuildWorksheetXml(IReadOnlyList<string[]> rows)
    {
        var builder = new StringBuilder();
        builder.Append("""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
            <sheetData>
            """);

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var rowNumber = rowIndex + 1;
            builder.Append(CultureInfo.InvariantCulture, $"<row r=\"{rowNumber}\">");
            for (var columnIndex = 0; columnIndex < rows[rowIndex].Length; columnIndex++)
            {
                var cell = $"{GetColumnName(columnIndex + 1)}{rowNumber}";
                builder.Append(CultureInfo.InvariantCulture, $"<c r=\"{cell}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{EscapeXml(rows[rowIndex][columnIndex])}</t></is></c>");
            }

            builder.Append("</row>");
        }

        builder.Append("</sheetData></worksheet>");
        return builder.ToString();
    }

    private static void WritePdf(Stream stream, IReadOnlyList<string> lines)
    {
        var pages = lines.Select(RemovePolishCharacters)
            .SelectMany(line => WrapPdfLine(line, 95))
            .Chunk(54)
            .ToList();
        var kids = string.Join(" ", Enumerable.Range(0, pages.Count).Select(index => $"{4 + index * 2} 0 R"));
        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            $"<< /Type /Pages /Kids [{kids}] /Count {pages.Count} >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
        };

        for (var index = 0; index < pages.Count; index++)
        {
            var content = BuildPdfContent(pages[index]);
            objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R >> >> /Contents {5 + index * 2} 0 R >>");
            objects.Add($"<< /Length {Encoding.ASCII.GetByteCount(content)} >>\nstream\n{content}\nendstream");
        }

        WriteAscii(stream, "%PDF-1.4\n");
        var offsets = new List<long>();

        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(stream.Position);
            WriteAscii(stream, $"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }

        var xrefPosition = stream.Position;
        WriteAscii(stream, $"xref\n0 {objects.Count + 1}\n");
        WriteAscii(stream, "0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            WriteAscii(stream, $"{offset:0000000000} 00000 n \n");
        }

        WriteAscii(stream, $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefPosition}\n%%EOF");
    }

    private static string BuildPdfContent(IReadOnlyList<string> lines)
    {
        var builder = new StringBuilder();
        builder.Append("BT\n/F1 10 Tf\n50 800 Td\n14 TL\n");

        foreach (var line in lines)
        {
            builder.Append('(').Append(EscapePdfText(line)).Append(") Tj\nT*\n");
        }

        builder.Append("ET");
        return builder.ToString();
    }

    private static IEnumerable<string> WrapPdfLine(string line, int maxLength)
    {
        if (line.Length <= maxLength)
        {
            yield return line;
            yield break;
        }

        for (var index = 0; index < line.Length; index += maxLength)
        {
            yield return line.Substring(index, Math.Min(maxLength, line.Length - index));
        }
    }

    private static string GetColumnName(int columnNumber)
    {
        var dividend = columnNumber;
        var columnName = string.Empty;

        while (dividend > 0)
        {
            var modulo = (dividend - 1) % 26;
            columnName = Convert.ToChar('A' + modulo) + columnName;
            dividend = (dividend - modulo) / 26;
        }

        return columnName;
    }

    private static void AddZipEntry(ZipArchive archive, string entryName, string content)
    {
        var entry = archive.CreateEntry(entryName);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static void WriteAscii(Stream stream, string text)
    {
        var bytes = Encoding.ASCII.GetBytes(text);
        stream.Write(bytes, 0, bytes.Length);
    }

    private static string EscapeXml(string value) => value
        .Replace("&", "&amp;", StringComparison.Ordinal)
        .Replace("<", "&lt;", StringComparison.Ordinal)
        .Replace(">", "&gt;", StringComparison.Ordinal)
        .Replace("\"", "&quot;", StringComparison.Ordinal)
        .Replace("'", "&apos;", StringComparison.Ordinal);

    private static string EscapePdfText(string value) => value
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("(", "\\(", StringComparison.Ordinal)
        .Replace(")", "\\)", StringComparison.Ordinal);

    private static string RemovePolishCharacters(string value)
    {
        var replacements = new Dictionary<char, char>
        {
            ['ą'] = 'a',
            ['ć'] = 'c',
            ['ę'] = 'e',
            ['ł'] = 'l',
            ['ń'] = 'n',
            ['ó'] = 'o',
            ['ś'] = 's',
            ['ż'] = 'z',
            ['ź'] = 'z',
            ['Ą'] = 'A',
            ['Ć'] = 'C',
            ['Ę'] = 'E',
            ['Ł'] = 'L',
            ['Ń'] = 'N',
            ['Ó'] = 'O',
            ['Ś'] = 'S',
            ['Ż'] = 'Z',
            ['Ź'] = 'Z',
        };

        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            builder.Append(replacements.GetValueOrDefault(character, character <= 127 ? character : '?'));
        }

        return builder.ToString();
    }
}
