using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MiniNetflix.Identity.DTOs;
using MiniNetflix.Identity.Errors;
using MiniNetflix.Identity.Services.Interfaces;

namespace MiniNetflix.Identity.Services.Impl
{
    /// <inheritdoc />
    public class SubscriptionClient : ISubscriptionClient
    {
        private readonly HttpClient _httpClient;

        public SubscriptionClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        /// <inheritdoc />
        public async Task<SubscriptionDto?> GetSubscriptionAsync(Guid userId)
        {
            // TODO (студенты): описать контракт сервиса Subscription (маршрут, DTO) и реализовать HTTP-вызов.
            try
            {
                using var response = await _httpClient.GetAsync($"api/subscriptions/{userId}");
                if (response.StatusCode == HttpStatusCode.NotFound)
                    return null;

                return await ReadSubscriptionAsync(response, userId);
            }
            catch (Exception ex) when (IsTransportOrJsonError(ex))
            {
                throw new ExternalServiceException("subscription_unavailable",
                    "Сервис подписок недоступен или вернул некорректный ответ");
            }
        }

        /// <inheritdoc />
        public async Task<SubscriptionDto> ChangeSubscriptionAsync(Guid userId, ChangeSubscriptionRequestDto request)
        {
            // TODO (студенты): описать контракт сервиса Subscription (маршрут, DTO) и реализовать HTTP-вызов.
            if (!IsKnownLevel(request.Level) || request.Months is < 1 or > 12)
                throw new BusinessException("invalid_subscription", "Укажите Free, Standard или Premium и срок от 1 до 12 месяцев");

            try
            {
                using var response = await _httpClient.PutAsJsonAsync($"api/subscriptions/{userId}", request);
                switch (response.StatusCode)
                {
                    case HttpStatusCode.BadRequest:
                        throw new BusinessException("subscription_rejected", "Сервис подписок отклонил параметры запроса");
                    case HttpStatusCode.NotFound:
                        throw new NotFoundException("subscription_user_not_found", "Пользователь не найден в сервисе подписок");
                    case HttpStatusCode.Conflict:
                        throw new ConflictException("subscription_conflict", "Изменение подписки конфликтует с её текущим состоянием");
                }

                return await ReadSubscriptionAsync(response, userId);
            }
            catch (Exception ex) when (IsTransportOrJsonError(ex))
            {
                throw new ExternalServiceException("subscription_unavailable",
                    "Сервис подписок недоступен или вернул некорректный ответ");
            }
        }

        private static async Task<SubscriptionDto> ReadSubscriptionAsync(HttpResponseMessage response, Guid userId)
        {
            if (!response.IsSuccessStatusCode)
                throw new ExternalServiceException("subscription_bad_status",
                    $"Сервис подписок вернул HTTP {(int)response.StatusCode}");

            SubscriptionDto? subscription;
            try
            {
                subscription = await response.Content.ReadFromJsonAsync<SubscriptionDto>();
            }
            catch (InvalidOperationException)
            {
                throw new ExternalServiceException("subscription_invalid_response", "Некорректный формат ответа сервиса подписок");
            }

            if (subscription == null || subscription.UserId != userId || !IsKnownLevel(subscription.Level)
                || subscription.StartsAt == default
                || (subscription.Level == "Free" && subscription.EndsAt.HasValue)
                || (subscription.Level != "Free" && (!subscription.EndsAt.HasValue || subscription.EndsAt.Value <= subscription.StartsAt)))
                throw new ExternalServiceException("subscription_invalid_response", "Сервис подписок вернул некорректные данные");

            return subscription;
        }

        private static bool IsKnownLevel(string? level) => level is "Free" or "Standard" or "Premium";

        private static bool IsTransportOrJsonError(Exception exception) =>
            exception is HttpRequestException or OperationCanceledException or JsonException;
    }
}

