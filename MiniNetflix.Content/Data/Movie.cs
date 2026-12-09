namespace MiniNetflix.Content.Data;

public class Movie
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Genre { get; set; } = string.Empty;
    public int ReleaseYear { get; set; }
    public string RequiredSubscriptionLevel { get; set; } = "Free";
    public DateTime CreatedAt { get; set; } = CreateTimestamp();

    private static DateTime CreateTimestamp()
    {
        var now = DateTime.UtcNow;
        // PostgreSQL сохраняет timestamp с точностью до микросекунды.
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
