using System.Text.Json.Serialization;
namespace MiniNetflix.Identity.DTOs
{
    /// <summary>
    /// DTO подписки пользователя (ответ от сервиса Subscription).
    /// </summary>
    public class SubscriptionDto
    {
        // Поля намеренно не добавлены.
        // Студенты самостоятельно добавят нужные свойства (тип подписки, даты, статус и т.д.).

        [JsonRequired]
        public Guid UserId { get; set; }

        [JsonRequired]
        public string Level { get; set; } = string.Empty;

        [JsonRequired]
        public bool IsActive { get; set; }

        [JsonRequired]
        public DateTimeOffset StartsAt { get; set; }

        [JsonRequired]
        public DateTimeOffset? EndsAt { get; set; }
    }
}

