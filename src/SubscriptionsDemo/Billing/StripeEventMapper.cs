using System.Globalization;
using Stripe;
using CheckoutSession = Stripe.Checkout.Session;

namespace SubscriptionsDemo.Billing;

/// <summary>Translates verified Stripe events into <see cref="BillingEvent"/> records.</summary>
public static class StripeEventMapper
{
    /// <summary>Returns null for event types the app does not handle.</summary>
    public static BillingEvent? Map(Event stripeEvent)
    {
        var occurredAt = new DateTimeOffset(DateTime.SpecifyKind(stripeEvent.Created, DateTimeKind.Utc));

        return stripeEvent.Type switch
        {
            EventTypes.CheckoutSessionCompleted
                when stripeEvent.Data.Object is CheckoutSession session => MapCheckout(stripeEvent.Id, occurredAt, session),

            EventTypes.CustomerSubscriptionCreated
                or EventTypes.CustomerSubscriptionUpdated
                or EventTypes.CustomerSubscriptionDeleted
                when stripeEvent.Data.Object is Subscription subscription => MapSubscription(stripeEvent.Id, occurredAt, subscription),

            _ => null,
        };
    }

    private static CheckoutCompleted? MapCheckout(string eventId, DateTimeOffset occurredAt, CheckoutSession session)
    {
        // Only subscription checkouts started by this app carry our user id.
        if (session.Mode != "subscription"
            || session.CustomerId is null
            || session.SubscriptionId is null
            || !int.TryParse(session.ClientReferenceId, NumberStyles.None, CultureInfo.InvariantCulture, out var userId))
        {
            return null;
        }

        return new CheckoutCompleted(eventId, occurredAt, userId, session.CustomerId, session.SubscriptionId);
    }

    private static SubscriptionChanged? MapSubscription(string eventId, DateTimeOffset occurredAt, Subscription subscription)
    {
        // This demo sells one price per subscription.
        var item = subscription.Items?.Data?.FirstOrDefault();
        if (item?.Price?.Id is not { } priceId)
        {
            return null;
        }

        DateTimeOffset? periodEnd = item.CurrentPeriodEnd == default
            ? null
            : new DateTimeOffset(DateTime.SpecifyKind(item.CurrentPeriodEnd, DateTimeKind.Utc));

        return new SubscriptionChanged(
            eventId,
            occurredAt,
            subscription.Id,
            subscription.CustomerId,
            priceId,
            subscription.Status,
            subscription.CancelAtPeriodEnd,
            periodEnd);
    }
}
