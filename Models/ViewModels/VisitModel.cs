using System.ComponentModel.DataAnnotations;

namespace Portfolio.Models;

public class VisitModel
{
    public Guid ViewId { get; set; }

    public Guid VisitId { get; set; }

    [Required]
    [RegularExpression("^(page|cv|message)$")]
    public string Kind { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^/(about|projects|contact|fun)?$")]
    public string Path { get; set; } = string.Empty;

    public int Seconds { get; set; }

    [StringLength(200)]
    public string? Referrer { get; set; }

    [Required]
    [RegularExpression("^(mobile|desktop)$")]
    public string Device { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(pl|en)$")]
    public string Language { get; set; } = string.Empty;
}
