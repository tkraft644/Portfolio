using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Portfolio.Hours;

public sealed class ProjectInput
{
    [StringLength(200)]
    public string? Client { get; set; }

    [StringLength(200)]
    public string? Project { get; set; }

    [Range(0, 1440)]
    public int? Minutes { get; set; }
}

public sealed class DayUpdate
{
    public int Revision { get; set; }

    [Range(0, 1440)]
    public int? Minutes { get; set; }

    [StringLength(4000)]
    public string? Note { get; set; }

    [StringLength(500)]
    public string? Tickets { get; set; }

    [MaxLength(30)]
    public List<ProjectInput> Projects { get; set; } = [];
}

public enum DayActionType
{
    Kind,
    AddProjectTime,
    AddBlankProject,
    RemoveProject,
    CopyPrevious,
    WholeDay,
    Tidy,
}

public sealed class DayAction
{
    public int Revision { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter<DayActionType>))]
    public DayActionType Type { get; set; }

    [MinLength(1), MaxLength(31)]
    public List<DateOnly> Dates { get; set; } = [];

    [JsonConverter(typeof(JsonStringEnumConverter<DayKind>))]
    public DayKind? Kind { get; set; }

    [StringLength(200)]
    public string? Client { get; set; }

    [StringLength(200)]
    public string? Project { get; set; }

    public int? Index { get; set; }
}

public sealed class RenameRequest
{
    public int Revision { get; set; }

    [Range(2000, 2100)]
    public int Year { get; set; }

    [Range(1, 12)]
    public int Month { get; set; }

    [Required, StringLength(200)]
    public string Client { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Project { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string NewClient { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string NewProject { get; set; } = string.Empty;
}

public sealed class RateInput
{
    [Range(2000, 2100)]
    public int Year { get; set; }

    [Range(1, 12)]
    public int Month { get; set; }

    [Range(0.01, 100000)]
    public decimal Rate { get; set; }
}

public sealed class CostInput
{
    [StringLength(200)]
    public string? Name { get; set; }

    [Range(0, 10000000)]
    public decimal Amount { get; set; }
}

public sealed class SettingsUpdate
{
    public int Revision { get; set; }

    [Range(0, 100)]
    public decimal PitRate { get; set; }

    [Range(0, 100)]
    public decimal ZusRate { get; set; }

    [Range(0, 100)]
    public decimal VatRate { get; set; }

    [MaxLength(200)]
    public List<RateInput> Rates { get; set; } = [];

    [MaxLength(100)]
    public List<CostInput> FixedCosts { get; set; } = [];
}

public sealed class RevisionRequest
{
    public int Revision { get; set; }
}
