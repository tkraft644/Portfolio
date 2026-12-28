using System.Text.Json.Serialization;

namespace Portfolio.Hours;

public enum DayKind
{
    Work,
    Free,
    TimeOff,
}

public sealed class ProjectEntry
{
    public string Client { get; set; } = string.Empty;

    public string Project { get; set; } = string.Empty;

    public int? Minutes { get; set; }

    [JsonIgnore]
    public bool IsBlank => string.IsNullOrWhiteSpace(Client) && string.IsNullOrWhiteSpace(Project) && Minutes is null or 0;

    public ProjectEntry Clone() => new() { Client = Client, Project = Project, Minutes = Minutes };
}

public sealed class DayRecord
{
    public const int FullDay = 8 * 60;

    public DateOnly Date { get; set; }

    public DayKind Kind { get; set; }

    public int? Minutes { get; set; }

    public string Note { get; set; } = string.Empty;

    public string Tickets { get; set; } = string.Empty;

    public List<ProjectEntry> Projects { get; set; } = [];

    public int? TotalMinutes() => Projects.Count > 0 ? Projects.Sum(project => project.Minutes ?? 0) : Minutes;

    public int WorkedMinutes() => Kind == DayKind.Work ? TotalMinutes() ?? 0 : 0;

    public int TimeOffMinutes() => Kind == DayKind.TimeOff ? Minutes ?? FullDay : 0;

    public int? DeviationMinutes() => Kind == DayKind.Work && TotalMinutes() is { } total ? total - FullDay : null;

    public bool IsMissingProject() => WorkedMinutes() > 0
        && (Projects.Count == 0 || Projects.Any(project =>
            string.IsNullOrWhiteSpace(project.Client) || string.IsNullOrWhiteSpace(project.Project)));

    public bool HasContent() => Minutes is not null || Projects.Count > 0 || !string.IsNullOrWhiteSpace(Note) || !string.IsNullOrWhiteSpace(Tickets);
}

public sealed class RateChange
{
    public int Year { get; set; }

    public int Month { get; set; }

    public decimal Rate { get; set; }
}

public sealed class FixedCost
{
    public string Name { get; set; } = string.Empty;

    public decimal Amount { get; set; }
}

public sealed class HoursData
{
    public int Version { get; set; } = 2;

    public bool IsDarkTheme { get; set; }

    public decimal PitRate { get; set; } = 12;

    public decimal ZusRate { get; set; } = 9;

    public decimal VatRate { get; set; } = 23;

    public List<RateChange> Rates { get; set; } = [];

    public List<FixedCost> FixedCosts { get; set; } = [];

    public List<DayRecord> Days { get; set; } = [];
}
