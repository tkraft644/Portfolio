using System.ComponentModel.DataAnnotations;

namespace Portfolio.Models;

public class AdminProjectEditViewModel
{
    [Required(ErrorMessage = "To pole jest wymagane.")]
    [StringLength(200)]
    public string Company { get; set; } = string.Empty;

    [Required(ErrorMessage = "To pole jest wymagane.")]
    [StringLength(300)]
    public string TitlePl { get; set; } = string.Empty;

    [Required(ErrorMessage = "To pole jest wymagane.")]
    [StringLength(300)]
    public string TitleEn { get; set; } = string.Empty;

    [Required(ErrorMessage = "To pole jest wymagane.")]
    [StringLength(4000)]
    public string DescriptionPl { get; set; } = string.Empty;

    [Required(ErrorMessage = "To pole jest wymagane.")]
    [StringLength(4000)]
    public string DescriptionEn { get; set; } = string.Empty;

    public string? Technologies { get; set; }
}
