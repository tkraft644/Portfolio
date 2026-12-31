namespace Portfolio.Models;

public class AdminScoreListItem
{
    public int Id { get; set; }

    public string PlayerName { get; set; } = string.Empty;
    public int Score { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
