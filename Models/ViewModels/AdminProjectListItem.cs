namespace Portfolio.Models;

public class AdminProjectListItem
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Company { get; set; }

    public int TechnologiesCount { get; set; }
}
