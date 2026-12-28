namespace Portfolio.Hours;

public sealed record DayView(
    DateOnly Date,
    string Kind,
    int? Minutes,
    int? TotalMinutes,
    int TimeOffMinutes,
    string Note,
    string Tickets,
    IReadOnlyList<ProjectEntry> Projects,
    bool Holiday,
    bool MissingProject,
    DateOnly? PreviousWorked);

public sealed record ProjectName(string Client, string Project);

public sealed record FinanceView(
    int BillableHours,
    decimal Net,
    decimal Vat,
    decimal Gross,
    decimal Pit,
    decimal Zus,
    decimal FixedCosts,
    int FixedCostCount,
    decimal Company,
    decimal Private,
    decimal VatRate,
    decimal PitRate,
    decimal ZusRate);

public sealed record MonthView(
    int Revision,
    int Year,
    int Month,
    IReadOnlyList<DayView> Days,
    MonthStats Stats,
    YearTotals YearToDate,
    IReadOnlyList<ClientTotal> Clients,
    IReadOnlyList<ProjectName> Recent,
    FinanceView Finance)
{
    public static MonthView Create(Workbook workbook, int revision, int year, int month)
    {
        var workedDates = workbook.StoredDays.Where(day => day.WorkedMinutes() > 0).Select(day => day.Date).ToList();
        var days = workbook.Month(year, month)
            .Select(day => new DayView(
                day.Date,
                day.Kind.ToString(),
                day.Minutes,
                day.TotalMinutes(),
                day.TimeOffMinutes(),
                day.Note,
                day.Tickets,
                day.Projects.Select(entry => entry.Clone()).ToList(),
                Holidays.IsHoliday(day.Date),
                day.IsMissingProject(),
                workedDates.Where(date => date < day.Date).Select(date => (DateOnly?)date).LastOrDefault()))
            .ToList();
        var finance = Reports.Finance(workbook, year, month);
        var data = workbook.Data;

        return new MonthView(
            revision,
            year,
            month,
            days,
            Reports.Month(workbook, year, month),
            Reports.YearToDate(workbook, year, month),
            Reports.Projects(workbook, year, month),
            Catalog.Recent(workbook).Select(item => new ProjectName(item.Client, item.Project)).ToList(),
            new FinanceView(
                finance.BillableHours,
                finance.Net,
                finance.Vat,
                finance.Gross,
                finance.Pit,
                finance.Zus,
                finance.FixedCosts,
                data.FixedCosts.Count,
                finance.Company,
                finance.Private,
                data.VatRate,
                data.PitRate,
                data.ZusRate));
    }
}

public sealed record YearMonth(int Month, int Worked, decimal Net, int Bank);

public sealed record YearClient(string Client, int Minutes, decimal Amount);

public sealed record YearView(int Year, int Worked, decimal Net, IReadOnlyList<YearMonth> Months, IReadOnlyList<YearClient> Clients)
{
    public static YearView Create(Workbook workbook, int year)
    {
        var months = Enumerable.Range(1, 12)
            .Select(month => (Month: month, Stats: Reports.Month(workbook, year, month)))
            .ToList();
        var worked = months.Where(item => item.Stats.Worked > 0).ToList();
        var clients = Enumerable.Range(1, 12)
            .SelectMany(month => Reports.Projects(workbook, year, month))
            .GroupBy(client => client.Client, StringComparer.Create(Formats.Polish, true))
            .Select(group => new YearClient(group.Key, group.Sum(item => item.Minutes), group.Sum(item => item.Amount)))
            .OrderByDescending(item => item.Minutes)
            .ToList();

        return new YearView(
            year,
            worked.Sum(item => item.Stats.Worked),
            worked.Sum(item => item.Stats.Net),
            months.Select(item => new YearMonth(item.Month, item.Stats.Worked, item.Stats.Net, item.Stats.Bank)).ToList(),
            clients);
    }
}

public sealed record SettingsView(
    int Revision,
    decimal PitRate,
    decimal ZusRate,
    decimal VatRate,
    IReadOnlyList<RateChange> Rates,
    IReadOnlyList<FixedCost> FixedCosts)
{
    public static SettingsView Create(Workbook workbook, int revision) => new(
        revision,
        workbook.Data.PitRate,
        workbook.Data.ZusRate,
        workbook.Data.VatRate,
        workbook.Data.Rates.OrderBy(rate => rate.Year).ThenBy(rate => rate.Month).ToList(),
        workbook.Data.FixedCosts);
}
