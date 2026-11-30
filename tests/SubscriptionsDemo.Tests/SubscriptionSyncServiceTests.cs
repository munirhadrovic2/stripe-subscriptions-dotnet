using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SubscriptionsDemo.Billing;
using SubscriptionsDemo.Data;

namespace SubscriptionsDemo.Tests;

public sealed class SubscriptionSyncServiceTests : IDisposable
{
    private static readonly DateTimeOffset T0 = new(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly AppDbContext db;
    private readonly SubscriptionSyncService sync;

    public SubscriptionSyncServiceTests()
    {
        connection.Open();
        db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        db.Database.EnsureCreated();
        sync = new SubscriptionSyncService(db, TimeProvider.System, NullLogger<SubscriptionSyncService>.Instance);
    }

    [Fact]
    public async Task Checkout_links_the_stripe_customer_to_the_user()
    {
        var user = await AddUserAsync();

        var result = await sync.ApplyAsync(Checkout("evt_1", user.Id, "cus_A"));

        Assert.Equal(SyncResult.Applied, result);
        Assert.Equal("cus_A", (await ReloadAsync(user)).StripeCustomerId);
    }

    [Fact]
    public async Task Subscription_event_arriving_before_checkout_still_reaches_the_user()
    {
        var user = await AddUserAsync();

        // Stripe often delivers customer.subscription.created before checkout.session.completed.
        await sync.ApplyAsync(Changed("evt_sub", "sub_A", "cus_A", "active", T0));
        await sync.ApplyAsync(Checkout("evt_checkout", user.Id, "cus_A"));

        var subscription = await db.CurrentSubscriptionAsync(await ReloadAsync(user));
        Assert.NotNull(subscription);
        Assert.True(subscription.GrantsAccess);
    }

    [Fact]
    public async Task Duplicate_delivery_is_applied_only_once()
    {
        var change = Changed("evt_1", "sub_A", "cus_A", "active", T0);

        Assert.Equal(SyncResult.Applied, await sync.ApplyAsync(change));
        Assert.Equal(SyncResult.Duplicate, await sync.ApplyAsync(change));

        Assert.Equal(1, await db.Subscriptions.CountAsync());
        Assert.Equal(1, await db.ProcessedWebhookEvents.CountAsync());
    }

    [Fact]
    public async Task Older_event_does_not_overwrite_newer_state()
    {
        await sync.ApplyAsync(Changed("evt_new", "sub_A", "cus_A", "canceled", T0.AddMinutes(5)));

        var result = await sync.ApplyAsync(Changed("evt_old", "sub_A", "cus_A", "active", T0));

        Assert.Equal(SyncResult.Stale, result);
        Assert.Equal("canceled", (await db.Subscriptions.SingleAsync()).Status);
    }

    [Theory]
    [InlineData("active", true)]
    [InlineData("trialing", true)]
    [InlineData("past_due", false)]
    [InlineData("canceled", false)]
    [InlineData("unpaid", false)]
    public async Task Only_active_and_trialing_subscriptions_grant_access(string status, bool expected)
    {
        await sync.ApplyAsync(Changed("evt_1", "sub_A", "cus_A", status, T0));

        Assert.Equal(expected, (await db.Subscriptions.SingleAsync()).GrantsAccess);
    }

    [Fact]
    public async Task Checkout_for_unknown_user_is_ignored_but_recorded()
    {
        var result = await sync.ApplyAsync(Checkout("evt_1", userId: 999, "cus_A"));

        Assert.Equal(SyncResult.Ignored, result);
        Assert.True(await db.ProcessedWebhookEvents.AnyAsync(e => e.EventId == "evt_1"));
    }

    public void Dispose()
    {
        db.Dispose();
        connection.Dispose();
    }

    private static CheckoutCompleted Checkout(string eventId, int userId, string customerId) =>
        new(eventId, T0, userId, customerId, "sub_A");

    private static SubscriptionChanged Changed(string eventId, string subscriptionId, string customerId, string status, DateTimeOffset at) =>
        new(eventId, at, subscriptionId, customerId, "price_pro", status, CancelAtPeriodEnd: false, at.AddMonths(1));

    private async Task<AppUser> AddUserAsync()
    {
        var user = new AppUser { Email = "ana@example.com" };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<AppUser> ReloadAsync(AppUser user)
    {
        await db.Entry(user).ReloadAsync();
        return user;
    }
}
