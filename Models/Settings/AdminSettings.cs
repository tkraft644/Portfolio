namespace Portfolio.Models.Settings;

public class AdminSettings
{
    public bool Enabled { get; set; }
    public string Password { get; set; } = string.Empty;

    public bool IsAvailable => Enabled && !string.IsNullOrWhiteSpace(Password);
}
