namespace MiniNetflix.Subscriptions.Contracts;

public sealed class SubscriptionUpdatedEvent
{
    public const string ExchangeName = "subscription.updated";

    public Guid UserId { get; init; }
    public required string OldSubscriptionLevel { get; init; }
    public required string NewSubscriptionLevel { get; init; }
    public DateTime UpdatedAt { get; init; }
}
