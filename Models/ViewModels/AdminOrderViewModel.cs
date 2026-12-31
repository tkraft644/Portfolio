using System.ComponentModel.DataAnnotations;

namespace Portfolio.Models;

public class AdminOrderViewModel
{
    [Required]
    public List<int> Ids { get; set; } = [];
}
