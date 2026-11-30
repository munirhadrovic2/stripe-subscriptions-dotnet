using SubscriptionsDemo.Billing;
using SubscriptionsDemo.Tests.TestSupport;

namespace SubscriptionsDemo.Tests;

public sealed class StripeEventMapperTests
{
    [Fact]
    public void Maps_checkout_session_completed()
    {
        var stripeEvent = StripeEvents.Parse(StripeEvents.CheckoutCompleted(userId: 42, customerId: "cus_A", subscriptionId: "sub_A"));

        var result = Assert.IsType<CheckoutCompleted>(StripeEventMapper.Map(stripeEvent));

        Assert.Equal("evt_checkout_1", result.EventId);
        Assert.Equal(42, result.UserId);
        Assert.Equal("cus_A", result.CustomerId);
        Assert.Equal("sub_A", result.SubscriptionId);
    }

    [Fact]
    public void Maps_subscription_update_with_price_status_and_period_end()
    {
        var stripeEvent = StripeEvents.Parse(StripeEvents.SubscriptionUpdated(
            priceId: "price_basic", status: "past_due", cancelAtPeriodEnd: true, currentPeriodEnd: 1_766_600_000));

        var result = Assert.IsType<SubscriptionChanged>(StripeEventMapper.Map(stripeEvent));

        Assert.Equal("sub_123", result.SubscriptionId);
        Assert.Equal("cus_123", result.CustomerId);
        Assert.Equal("price_basic", result.PriceId);
        Assert.Equal("past_due", result.Status);
        Assert.True(result.CancelAtPeriodEnd);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1_766_600_000), result.CurrentPeriodEnd);
    }

    [Theory]
    [InlineData("customer.subscription.created")]
    [InlineData("customer.subscription.deleted")]
    public void Maps_other_subscription_lifecycle_events(string type)
    {
        var stripeEvent = StripeEvents.Parse(StripeEvents.SubscriptionUpdated(type: type));

        Assert.IsType<SubscriptionChanged>(StripeEventMapper.Map(stripeEvent));
    }

    [Fact]
    public void Ignores_event_types_the_app_does_not_use()
    {
        Assert.Null(StripeEventMapper.Map(StripeEvents.Parse(StripeEvents.Unhandled())));
    }

    [Fact]
    public void Ignores_checkouts_that_are_not_subscriptions()
    {
        var stripeEvent = StripeEvents.Parse(StripeEvents.CheckoutCompleted(mode: "payment"));

        Assert.Null(StripeEventMapper.Map(stripeEvent));
    }
}
