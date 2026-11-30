namespace SubscriptionsDemo.Billing;

/// <summary>
/// The subset of Stripe webhook events this app cares about, as plain records.
/// The rest of the app never touches Stripe's SDK types.
/// </summary>
public abstract record BillingEvent(string EventId, DateTimeOffset OccurredAt);

/// <summary>checkout.session.completed: the user paid; link their Stripe customer to our user.</summary>
public sealed record CheckoutCompleted(
    string EventId,
    DateTimeOffset OccurredAt,
    int UserId,
    string CustomerId,
    string SubscriptionId) : BillingEvent(EventId, OccurredAt);

/// <summary>customer.subscription.created / updated / deleted: the subscription's state changed.</summary>
public sealed record SubscriptionChanged(
    string EventId,
    DateTimeOffset OccurredAt,
    string SubscriptionId,
    string CustomerId,
    string PriceId,
    string Status,
    bool CancelAtPeriodEnd,
    DateTimeOffset? CurrentPeriodEnd) : BillingEvent(EventId, OccurredAt);
