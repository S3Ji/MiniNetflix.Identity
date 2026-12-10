using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace MiniNetflix.Subscriptions.Data;

public sealed class SubscriptionDbContext(DbContextOptions<SubscriptionDbContext> options) : DbContext(options)
{
    public const string UserIdIndex = "UX_Subscriptions_UserId";

    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Subscription>(entity =>
        {
            entity.HasIndex(subscription => subscription.UserId).IsUnique().HasDatabaseName(UserIdIndex);
            entity.Property(subscription => subscription.SubscriptionLevel).HasMaxLength(16);
            // Npgsql maps a uint row version to PostgreSQL's xmin system column.
            entity.Property(subscription => subscription.Version).IsRowVersion();
        });

        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}
