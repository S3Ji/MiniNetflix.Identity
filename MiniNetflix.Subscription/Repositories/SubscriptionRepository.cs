using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MiniNetflix.Subscriptions.Data;
using MiniNetflix.Subscriptions.Errors;
using Npgsql;

namespace MiniNetflix.Subscriptions.Repositories;

public interface ISubscriptionRepository
{
    Task<Subscription?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken);
    Task CreateAsync(Subscription subscription, CancellationToken cancellationToken);
    Task UpdateAsync(Subscription subscription, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken);
}

public sealed class SubscriptionRepository(SubscriptionDbContext db) : ISubscriptionRepository
{
    public Task<Subscription?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        return db.Subscriptions.AsNoTracking()
            .FirstOrDefaultAsync(subscription => subscription.UserId == userId, cancellationToken);
    }

    public Task CreateAsync(Subscription subscription, CancellationToken cancellationToken)
    {
        db.Subscriptions.Add(subscription);
        return SaveChangesAsync(cancellationToken);
    }

    public Task UpdateAsync(Subscription subscription, CancellationToken cancellationToken)
    {
        db.Subscriptions.Update(subscription);
        return SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw SubscriptionConflictException.ConcurrentChange(exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: SubscriptionDbContext.UserIdIndex })
        {
            throw SubscriptionConflictException.ConcurrentChange(exception);
        }
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        return db.Database.BeginTransactionAsync(cancellationToken);
    }
}
