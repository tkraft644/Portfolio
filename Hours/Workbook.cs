namespace Portfolio.Hours;

public sealed class Workbook
{
    private readonly Dictionary<DateOnly, DayRecord> _days;

    public Workbook(HoursData data)
    {
        Data = data;
        _days = data.Days.GroupBy(day => day.Date).ToDictionary(group => group.Key, group => group.Last());
    }

    public HoursData Data { get; }

    public IEnumerable<DayRecord> StoredDays => _days.Values.OrderBy(day => day.Date);

    public DayRecord Day(DateOnly date)
    {
        if (!_days.TryGetValue(date, out var day))
        {
            day = new DayRecord { Date = date, Kind = Holidays.DefaultKind(date) };
            _days[date] = day;
        }

        return day;
    }

    public IReadOnlyList<DayRecord> Month(int year, int month) =>
        Enumerable.Range(1, DateTime.DaysInMonth(year, month))
            .Select(day => Day(new DateOnly(year, month, day)))
            .ToList();

    public void SetKind(DayRecord day, DayKind kind)
    {
        if (day.Kind == kind)
        {
            return;
        }

        day.Kind = kind;
        if (kind == DayKind.TimeOff)
        {
            day.Minutes = DayRecord.FullDay;
        }
        else if (kind == DayKind.Work && day.Projects.Count == 0 && day.Minutes == DayRecord.FullDay)
        {
            day.Minutes = null;
        }
    }

    public DayRecord? PreviousWorkedDay(DateOnly date) =>
        _days.Values.Where(day => day.Date < date && day.WorkedMinutes() > 0).MaxBy(day => day.Date);

    public void CopyWork(DayRecord source, DayRecord target)
    {
        target.Kind = DayKind.Work;
        target.Minutes = source.Minutes;
        target.Projects = source.Projects.Select(project => project.Clone()).ToList();
        target.Note = source.Note;
        target.Tickets = source.Tickets;
    }

    public void AddProjectTime(DayRecord day, string client, string project)
    {
        if (day.Kind != DayKind.Work)
        {
            day.Kind = DayKind.Work;
            day.Minutes = null;
        }

        var blank = day.Projects.FirstOrDefault(entry =>
            string.IsNullOrWhiteSpace(entry.Client) && string.IsNullOrWhiteSpace(entry.Project));
        if (blank is not null)
        {
            blank.Client = client;
            blank.Project = project;
            return;
        }

        var minutes = day.Projects.Count == 0
            ? day.Minutes is > 0 ? day.Minutes.Value : DayRecord.FullDay
            : Math.Max(0, DayRecord.FullDay - day.TotalMinutes()!.Value);
        day.Projects.Add(new ProjectEntry { Client = client, Project = project, Minutes = minutes });
    }

    public void SetWholeDay(DayRecord day, string client, string project)
    {
        var minutes = day.Kind == DayKind.Work && day.TotalMinutes() is > 0 and var total ? total : DayRecord.FullDay;
        day.Kind = DayKind.Work;
        day.Minutes = minutes;
        day.Projects = [new ProjectEntry { Client = client, Project = project, Minutes = minutes }];
    }

    public void AddBlankProject(DayRecord day)
    {
        var minutes = day.Projects.Count == 0
            ? day.Minutes
            : DayRecord.FullDay - day.TotalMinutes()!.Value is > 0 and var left ? left : null;
        day.Projects.Add(new ProjectEntry { Minutes = minutes });
    }

    public void RemoveProject(DayRecord day, ProjectEntry entry)
    {
        var total = day.TotalMinutes();
        if (day.Projects.Remove(entry) && day.Projects.Count == 0)
        {
            day.Minutes = total is > 0 ? total : null;
        }
    }

    public void Tidy(DayRecord day)
    {
        var total = day.TotalMinutes();
        day.Projects.RemoveAll(entry => entry.IsBlank);
        if (day.Projects.Count == 0)
        {
            day.Minutes = total is > 0 ? total : day.Minutes;
        }
        else
        {
            day.Minutes = day.Kind == DayKind.TimeOff ? day.Minutes : day.TotalMinutes();
        }

        foreach (var entry in day.Projects)
        {
            (entry.Client, entry.Project) = Catalog.Canonical(this, entry, entry.Client, entry.Project);
        }
    }

    public HoursData Snapshot()
    {
        Data.Days = StoredDays
            .Where(day => day.Kind != Holidays.DefaultKind(day.Date) || day.HasContent())
            .ToList();
        return Data;
    }
}
