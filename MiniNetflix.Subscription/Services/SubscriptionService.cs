using AutoMapper;
using MassTransit;
using MiniNetflix.Subscriptions.Contracts;
using MiniNetflix.Subscriptions.Data;
using MiniNetflix.Subscriptions.DTOs;
using MiniNetflix.Subscriptions.Errors;
using MiniNetflix.Subscriptions.Repositories;

namespace MiniNetflix.Subscriptions.Services;

public interface ISubscriptionService
{
    Task<SubscriptionDto> GetCurrentAsync(Guid userId, CancellationToken cancellationToken);
    Task<SubscriptionDto> UpgradeAsync(Guid userId, string newLevel, CancellationToken cancellationToken);
    Task<SubscriptionDto> ChangeAsync(Guid userId, string newLevel, CancellationToken cancellationToken);
}

public sealed class SubscriptionService(
    ISubscriptionRepository repository, IPublishEndpoint publishEndpoint, IMapper mapper) : ISubscriptionService
{
    public async Task<SubscriptionDto> GetCurrentAsync(Guid userId, CancellationToken cancellationToken)
    {
        var subscription = await repository.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new SubscriptionNotFoundException();
        return mapper.Map<SubscriptionDto>(subscription);
    }

    public Task<SubscriptionDto> UpgradeAsync(Guid userId, string newLevel, CancellationToken cancellationToken)
    {
        if (newLevel != "Premium")
            throw new InvalidSubscriptionLevelException("Для повышения подписки укажите Premium.");

        return ChangeAsync(userId, newLevel, cancellationToken);
    }

    public async Task<SubscriptionDto> ChangeAsync(Guid userId, string newLevel, CancellationToken cancellationToken)
    {
        if (newLevel is not ("Free" or "Premium"))
            throw new InvalidSubscriptionLevelException("Укажите уровень подписки Free или Premium.");

        await using var transaction = await repository.BeginTransactionAsync(cancellationToken);
        var existing = await repository.GetByUserIdAsync(userId, cancellationToken);
        var oldLevel = existing?.SubscriptionLevel ?? "Free";
        if (oldLevel == newLevel)
            throw new SubscriptionConflictException("У пользователя уже установлен этот уровень подписки.");

        var subscription = existing ?? new Subscription { UserId = userId };
        var now = DateTime.UtcNow;
        // PostgreSQL хранит timestamp с точностью до микросекунды.
        var updatedAt = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
        subscription.SubscriptionLevel = newLevel;
        subscription.StartedAt = updatedAt;
        subscription.ExpiresAt = null;
        subscription.UpdatedAt = updatedAt;
        if (existing is null)
            await repository.CreateAsync(subscription, cancellationToken);
        else
            await repository.UpdateAsync(subscription, cancellationToken);

        // IPublishEndpoint записывает сообщение в Bus Outbox текущего DbContext.
        // RabbitMQ получит его только после фиксации транзакции.
        await publishEndpoint.Publish(new SubscriptionUpdatedEvent
        {
            UserId = userId,
            OldSubscriptionLevel = oldLevel,
            NewSubscriptionLevel = newLevel,
            UpdatedAt = updatedAt
        }, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return mapper.Map<SubscriptionDto>(subscription);
    }
}
