using System.Globalization;

namespace Portfolio.Hours;

public static class Formats
{
    public static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");

    public static bool TryParseDuration(string? text, out int minutes)
    {
        minutes = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var normalized = text.Trim().TrimEnd('h', 'H').Trim();
        if (normalized.Contains(':'))
        {
            var parts = normalized.Split(':', StringSplitOptions.TrimEntries);
            if (parts.Length != 2
                || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var hours)
                || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var rest)
                || hours > 24
                || rest > 59)
            {
                return false;
            }

            minutes = hours * 60 + rest;
            return true;
        }

        if (!decimal.TryParse(normalized.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            || value > 24)
        {
            return false;
        }

        minutes = (int)Math.Round(value * 60, MidpointRounding.AwayFromZero);
        return true;
    }

    public static bool TryParseNumber(string? text, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var normalized = text.Replace("zł", "", StringComparison.OrdinalIgnoreCase)
            .Replace("%", "")
            .Replace(" ", "")
            .Replace(" ", "")
            .Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    public static string Duration(int minutes) => $"{Math.Abs(minutes) / 60}:{Math.Abs(minutes) % 60:00}";

    public static string SignedDuration(int minutes) => minutes switch
    {
        0 => "0:00",
        > 0 => $"+{Duration(minutes)}",
        _ => $"-{Duration(minutes)}",
    };

    public static string DecimalHours(int minutes) => (minutes / 60m).ToString("0.00", Polish);

    public static string Money(decimal value) => value.ToString("C2", Polish);

    public static string MonthName(int year, int month) =>
        Polish.TextInfo.ToTitleCase(new DateTime(year, month, 1).ToString("MMMM yyyy", Polish));
}
