using System.ComponentModel.DataAnnotations;

namespace Portfolio.Models;

public class LoginRequest
{
    [Required(ErrorMessage = "Podaj hasło.")]
    [StringLength(200)]
    public string Password { get; set; } = string.Empty;
}
