using System.Globalization;
using System.Text.RegularExpressions;

namespace Portfolio.Payments;

public static partial class PaymentsImport
{
    public const string SavingsAccount = "Oszczędnościowe";

    private const int ScannedRows = 60;

    private sealed record SheetBalance(decimal Value, bool Chained);

    private static readonly string[] MonthNames =
    [
        "styczeń", "luty", "marzec", "kwiecień", "maj", "czerwiec",
        "lipiec", "sierpień", "wrzesień", "październik", "listopad", "grudzień",
    ];

    private static readonly Dictionary<string, string> AccountHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Firmowe"] = "Firmowe",
        ["Na firmowe"] = "Firmowe",
        ["Na PKO"] = "PKO",
        ["Oszczędnościowe"] = SavingsAccount,
        ["Przelew na oszczędnościowe"] = SavingsAccount,
    };

    public static IReadOnlyList<PaymentMonth> Read(Stream stream, DateOnly today)
    {
        var found = Spreadsheet.Read(stream)
            .Select(ReadMonth)
            .OfType<(PaymentMonth Month, SheetBalance? Balance)>()
            .DistinctBy(x => (x.Month.Year, x.Month.Month))
            .OrderBy(x => x.Month.Year)
            .ThenBy(x => x.Month.Month)
            .ToList();
        KeepSheetBalances(found, today);
        var months = found.Select(x => x.Month).ToList();

        return months.Count > 0
            ? months
            : throw new SpreadsheetException("W pliku nie ma arkuszy miesięcznych, np. „Grudzień 2026” z kolumnami „Koszty stałe” i „Koszty zmienne”.");
    }

    private static void KeepSheetBalances(List<(PaymentMonth Month, SheetBalance? Balance)> months, DateOnly today)
    {
        var balance = 0m;
        foreach (var (month, sheet) in months)
        {
            var taxed = month.Incomes.Where(x => x.Taxed).Sum(x => x.Amount);
            var done = month.Fixed.Concat(month.Variable)
                .Where(x => x.Account == SavingsAccount && x.Status == PaymentStatus.Paid)
                .Sum(x => x.Percent is { } percent ? Math.Round(taxed * percent / 100, 2) : x.Amount);
            var past = month.Year < today.Year || (month.Year == today.Year && month.Month < today.Month);
            var keep = sheet is not null && (past || !sheet.Chained) && Math.Abs(sheet.Value - balance - done) > 0.01m;
            month.SavingsStart = keep ? sheet!.Value - done : null;
            balance = (month.SavingsStart ?? balance) + done;
        }
    }

    private static (PaymentMonth Month, SheetBalance? Balance)? ReadMonth(Sheet sheet)
    {
        var parts = sheet.Name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2
            || Array.FindIndex(MonthNames, name => name.Equals(parts[0], StringComparison.OrdinalIgnoreCase)) is var index && index < 0
            || !int.TryParse(parts[1], out var year)
            || year is < 2000 or > 2100)
        {
            return null;
        }

        var fixedHeader = Find(sheet, "Koszty stałe");
        var variableHeader = Find(sheet, "Koszty zmienne");
        if (fixedHeader is null || variableHeader is null)
        {
            return null;
        }

        var incomes = ReadIncomes(sheet);
        var items = new Dictionary<(int Column, int Row), PaymentItem>();
        var month = new PaymentMonth
        {
            Year = year,
            Month = index + 1,
            Fixed = ReadItems(sheet, fixedHeader.Value, items, incomes),
            Variable = ReadItems(sheet, variableHeader.Value, items, incomes),
            Incomes = incomes.Values.ToList(),
        };

        foreach (var ((column, row), cell) in sheet.Cells.OrderBy(x => x.Key.Row).ThenBy(x => x.Key.Column))
        {
            if (cell.Text is null || !AccountHeaders.TryGetValue(cell.Text, out var account))
            {
                continue;
            }

            foreach (var address in References(sheet.At(column, row + 1).Formula))
            {
                if (items.TryGetValue(address, out var item))
                {
                    item.Account = account;
                }
            }

        }

        if (Find(sheet, "ZOSTAJE") is { } remaining && sheet.At(remaining.Column, remaining.Row + 1).Formula is { } formula)
        {
            MarkOutsideBudget(formula, items);
        }

        SheetBalance? balance = null;
        if (Find(sheet, "Konto oszczędnościowe") is { } savings)
        {
            var cell = sheet.At(savings.Column + 1, savings.Row + 1);
            balance = cell.Number is { } value ? new SheetBalance(value, cell.Formula?.Contains('!') == true) : null;
        }

        return (month, balance);
    }

    private static void MarkOutsideBudget(string formula, Dictionary<(int Column, int Row), PaymentItem> items)
    {
        var summed = References(string.Join(' ', SumPattern().Matches(formula).Select(x => x.Value))).ToHashSet();
        var added = References(SumPattern().Replace(formula, string.Empty), added: true).ToHashSet();
        var columns = items.Keys.Where(summed.Contains).Select(x => x.Column).ToHashSet();
        foreach (var (address, item) in items)
        {
            item.OutsideBudget = added.Contains(address) || (columns.Contains(address.Column) && !summed.Contains(address));
        }
    }

    private static Dictionary<(int Column, int Row), Income> ReadIncomes(Sheet sheet)
    {
        var incomes = new Dictionary<(int Column, int Row), Income>();
        if (Find(sheet, "Godziny robocze") is not { } header)
        {
            return incomes;
        }

        foreach (var column in new[] { header.Column, header.Column + 1 })
        {
            var name = sheet.At(column, header.Row + 1).Text;
            var amount = sheet.At(column, header.Row + 3);
            if (string.IsNullOrEmpty(name) || amount.Number is null)
            {
                continue;
            }

            var hours = sheet.At(column, header.Row + 2).Number;
            var rate = Rate(amount.Formula, Name(column, header.Row + 2));
            var hourly = hours is not null && rate is not null;
            incomes[(column, header.Row + 3)] = new Income
            {
                Name = Trim(name, 100),
                Amount = Math.Max(0, amount.Number.Value),
                Hours = hourly ? hours : null,
                Rate = hourly ? rate : null,
            };
        }

        return incomes;
    }

    private static List<PaymentItem> ReadItems(
        Sheet sheet,
        (int Column, int Row) header,
        Dictionary<(int Column, int Row), PaymentItem> items,
        Dictionary<(int Column, int Row), Income> incomes)
    {
        var list = new List<PaymentItem>();
        for (var row = header.Row + 1; row <= header.Row + ScannedRows && list.Count < PaymentMonth.MaxItems; row++)
        {
            var name = sheet.At(header.Column, row).Text;
            if (string.IsNullOrEmpty(name) || decimal.TryParse(name, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
            {
                continue;
            }

            var amount = sheet.At(header.Column + 1, row);
            var mark = sheet.At(header.Column + 2, row).Text;
            var item = new PaymentItem
            {
                Name = Trim(name, 100),
                Amount = Math.Max(0, amount.Number ?? 0),
                Status = string.IsNullOrEmpty(mark)
                    ? PaymentStatus.Open
                    : mark.Equals("x", StringComparison.OrdinalIgnoreCase) ? PaymentStatus.Paid : PaymentStatus.Company,
            };

            var percent = PercentPattern().Match(amount.Formula ?? string.Empty);
            if (percent.Success
                && Spreadsheet.Address(percent.Groups[1].Value) is { } source
                && incomes.TryGetValue(source, out var income))
            {
                item.Percent = decimal.Parse(percent.Groups[2].Value, CultureInfo.InvariantCulture);
                income.Taxed = true;
            }

            list.Add(item);
            items[(header.Column + 1, row)] = item;
        }

        return list;
    }

    private static decimal? Rate(string? formula, string hoursCell)
    {
        var text = (formula ?? string.Empty).Trim('(', ')');
        var factors = text.Split('*');
        if (factors.Length != 2)
        {
            return null;
        }

        var other = factors[0] == hoursCell ? factors[1] : factors[1] == hoursCell ? factors[0] : null;
        return decimal.TryParse(other, NumberStyles.Number, CultureInfo.InvariantCulture, out var rate) ? rate : null;
    }

    private static IEnumerable<(int Column, int Row)> References(string? formula, bool added = false)
    {
        var pattern = added ? AddedPattern() : RangePattern();
        foreach (Match match in pattern.Matches(formula ?? string.Empty))
        {
            if (Spreadsheet.Address(match.Groups[1].Value) is not { } from)
            {
                continue;
            }

            var to = match.Groups[2].Success ? Spreadsheet.Address(match.Groups[2].Value) ?? from : from;
            for (var column = from.Column; column <= Math.Min(to.Column, from.Column + 5); column++)
            {
                for (var row = from.Row; row <= Math.Min(to.Row, from.Row + ScannedRows); row++)
                {
                    yield return (column, row);
                }
            }
        }
    }

    private static (int Column, int Row)? Find(Sheet sheet, string text)
    {
        var found = sheet.Cells
            .Where(x => text.Equals(x.Value.Text, StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Key.Row)
            .Select(x => x.Key)
            .ToList();
        return found.Count > 0 ? found[0] : null;
    }

    private static string Name(int column, int row)
    {
        var letters = string.Empty;
        for (; column > 0; column = (column - 1) / 26)
        {
            letters = (char)('A' + (column - 1) % 26) + letters;
        }

        return letters + row;
    }

    private static string Trim(string text, int length) => text.Length <= length ? text : text[..length];

    [GeneratedRegex(@"^\(?([A-Z]+[0-9]+)\*([0-9]+(?:\.[0-9]+)?)%\)?$")]
    private static partial Regex PercentPattern();

    [GeneratedRegex(@"(?<![!A-Z0-9])([A-Z]+[0-9]+)(?::([A-Z]+[0-9]+))?")]
    private static partial Regex RangePattern();

    [GeneratedRegex(@"\+([A-Z]+[0-9]+)(?::([A-Z]+[0-9]+))?")]
    private static partial Regex AddedPattern();

    [GeneratedRegex(@"SUM\([^)]*\)")]
    private static partial Regex SumPattern();
}
