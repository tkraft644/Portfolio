namespace Portfolio.Hours;

public sealed record MonthStats(
    int Worked,
    int Target,
    int Workdays,
    int FreeDays,
    int Deviation,
    int EnteredDays,
    int TimeOff,
    int MissingProjects,
    decimal Rate,
    decimal Net,
    decimal Plan)
{
    public int Bank => Deviation - TimeOff;
}

public sealed record YearTotals(decimal Net, decimal Plan, int TimeOff);

public sealed record FinanceSummary(
    int BillableHours,
    decimal Net,
    decimal Vat,
    decimal Gross,
    decimal Pit,
    decimal Zus,
    decimal FixedCosts)
{
    public decimal Private => Gross - Vat - Pit - Zus - FixedCosts;

    public decimal Company => Gross - Private;
}

public sealed record WorkItem(DateOnly Date, int Minutes, string Note, string Tickets);

public sealed record ProjectTotal(string Client, string Project, int Minutes, decimal Amount, IReadOnlyList<WorkItem> Items);

public sealed record ClientTotal(string Client, int Minutes, decimal Amount, IReadOnlyList<ProjectTotal> Projects);

public static class Reports
{
    public const string NoClient = "Bez klienta";
    public const string NoProject = "Bez projektu";

    public static decimal RateFor(HoursData data, int year, int month)
    {
        var ordered = data.Rates.OrderBy(rate => rate.Year).ThenBy(rate => rate.Month).ToList();
        var current = ordered.LastOrDefault(rate => rate.Year < year || (rate.Year == year && rate.Month <= month));
        return (current ?? ordered.FirstOrDefault())?.Rate ?? 0;
    }

    public static MonthStats Month(Workbook workbook, int year, int month)
    {
        var days = workbook.Month(year, month);
        var rate = RateFor(workbook.Data, year, month);
        var worked = days.Sum(day => day.WorkedMinutes());
        var workdays = days.Count(day => day.Kind == DayKind.Work);
        var target = workdays * DayRecord.FullDay;
        return new MonthStats(
            worked,
            target,
            workdays,
            days.Count - workdays,
            days.Sum(day => day.DeviationMinutes() ?? 0),
            days.Count(day => day.DeviationMinutes() is not null),
            days.Sum(day => day.TimeOffMinutes()),
            days.Count(day => day.IsMissingProject()),
            rate,
            worked / 60m * rate,
            target / 60m * rate);
    }

    public static YearTotals YearToDate(Workbook workbook, int year, int month)
    {
        var stats = Enumerable.Range(1, month).Select(number => Month(workbook, year, number)).ToList();
        return new YearTotals(stats.Sum(item => item.Net), stats.Sum(item => item.Plan), stats.Sum(item => item.TimeOff));
    }

    public static FinanceSummary Finance(Workbook workbook, int year, int month)
    {
        var data = workbook.Data;
        var stats = Month(workbook, year, month);
        var hours = stats.Worked / 60;
        var net = hours * stats.Rate;
        var vat = net * data.VatRate / 100m;
        return new FinanceSummary(
            hours,
            net,
            vat,
            net + vat,
            net * data.PitRate / 100m,
            net * data.ZusRate / 100m,
            data.FixedCosts.Sum(cost => cost.Amount));
    }

    public static IReadOnlyList<ClientTotal> Projects(Workbook workbook, int year, int month)
    {
        var rate = RateFor(workbook.Data, year, month);
        var items = new List<(string Client, string Project, WorkItem Item)>();
        foreach (var day in workbook.Month(year, month).Where(day => day.Kind == DayKind.Work))
        {
            foreach (var entry in day.Projects.Where(entry => entry.Minutes is > 0))
            {
                items.Add((
                    string.IsNullOrWhiteSpace(entry.Client) ? NoClient : entry.Client.Trim(),
                    string.IsNullOrWhiteSpace(entry.Project) ? NoProject : entry.Project.Trim(),
                    new WorkItem(day.Date, entry.Minutes!.Value, day.Note, day.Tickets)));
            }

            if (day.Projects.Count == 0 && day.Minutes is > 0)
            {
                items.Add((NoClient, NoProject, new WorkItem(day.Date, day.Minutes.Value, day.Note, day.Tickets)));
            }
        }

        var comparer = StringComparer.Create(Formats.Polish, true);
        return items
            .GroupBy(item => item.Client, comparer)
            .Select(client =>
            {
                var projects = client
                    .GroupBy(item => item.Project, comparer)
                    .Select(project =>
                    {
                        var minutes = project.Sum(item => item.Item.Minutes);
                        return new ProjectTotal(
                            client.First().Client,
                            project.First().Project,
                            minutes,
                            minutes / 60m * rate,
                            project.Select(item => item.Item).OrderBy(item => item.Date).ToList());
                    })
                    .OrderByDescending(project => project.Minutes)
                    .ToList();
                var total = projects.Sum(project => project.Minutes);
                return new ClientTotal(client.First().Client, total, total / 60m * rate, projects);
            })
            .OrderByDescending(client => client.Minutes)
            .ToList();
    }
}
