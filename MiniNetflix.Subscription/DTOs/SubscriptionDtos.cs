using System.ComponentModel.DataAnnotations;

namespace MiniNetflix.Subscriptions.DTOs;

public sealed record SubscriptionDto(
    Guid UserId,
    string SubscriptionLevel,
    DateTime StartedAt,
    DateTime? ExpiresAt,
    DateTime UpdatedAt);

public sealed class ChangeSubscriptionRequestDto
{
    [Required]
    public string NewSubscriptionLevel { get; set; } = string.Empty;
}
