using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace SubscriptionsDemo.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();

    public DbSet<UserSubscription> Subscriptions => Set<UserSubscription>();

    public DbSet<ProcessedWebhookEvent> ProcessedWebhookEvents => Set<ProcessedWebhookEvent>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite has no native DateTimeOffset type and can't ORDER BY it. Storing it as a
        // 64-bit number keeps sorting and comparisons in the database. Not needed on SQL Server.
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(user =>
        {
            user.HasIndex(u => u.Email).IsUnique();
            user.HasIndex(u => u.StripeCustomerId).IsUnique();
            user.Property(u => u.Email).HasMaxLength(320);
            user.Property(u => u.StripeCustomerId).HasMaxLength(255);
        });

        modelBuilder.Entity<UserSubscription>(subscription =>
        {
            subscription.HasIndex(s => s.StripeSubscriptionId).IsUnique();
            subscription.Property(s => s.StripeSubscriptionId).HasMaxLength(255);
            subscription.Property(s => s.StripeCustomerId).HasMaxLength(255);
            subscription.Property(s => s.PriceId).HasMaxLength(255);
            subscription.Property(s => s.Status).HasMaxLength(50);
        });

        modelBuilder.Entity<ProcessedWebhookEvent>(processed =>
        {
            processed.HasKey(e => e.EventId);
            processed.Property(e => e.EventId).HasMaxLength(255);
        });
    }
}
