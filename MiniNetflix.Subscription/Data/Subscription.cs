namespace MiniNetflix.Subscriptions.Data;

public sealed class Subscription
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string SubscriptionLevel { get; set; } = "Free";
    public DateTime StartedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public uint Version { get; set; }
}
