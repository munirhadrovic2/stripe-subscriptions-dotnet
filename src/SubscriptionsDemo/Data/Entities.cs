namespace SubscriptionsDemo.Data;

public sealed class AppUser
{
    public int Id { get; set; }

    public required string Email { get; set; }

    /// <summary>Set once the user completes their first Stripe Checkout.</summary>
    public string? StripeCustomerId { get; set; }
}

/// <summary>
/// Local copy of a Stripe subscription, keyed by Stripe IDs rather than our user ID:
/// Stripe does not guarantee event order, so a subscription event may arrive before the
/// checkout event that tells us which user owns the customer.
/// </summary>
public sealed class UserSubscription
{
    public int Id { get; set; }

    public required string StripeSubscriptionId { get; set; }

    public required string StripeCustomerId { get; set; }

    public required string PriceId { get; set; }

    /// <summary>Stripe status: active, trialing, past_due, canceled, unpaid, incomplete, ...</summary>
    public required string Status { get; set; }

    public bool CancelAtPeriodEnd { get; set; }

    public DateTimeOffset? CurrentPeriodEnd { get; set; }

    /// <summary>Creation time of the newest Stripe event applied, used to ignore out-of-order deliveries.</summary>
    public DateTimeOffset LastEventAt { get; set; }

    /// <summary>Whether this subscription currently grants access to paid features.</summary>
    public bool GrantsAccess => Status is SubscriptionStatuses.Active or SubscriptionStatuses.Trialing;
}

/// <summary>Stripe event IDs already handled, so webhook retries are processed exactly once.</summary>
public sealed class ProcessedWebhookEvent
{
    public required string EventId { get; set; }

    public DateTimeOffset ProcessedAt { get; set; }
}

public static class SubscriptionStatuses
{
    public const string Active = "active";
    public const string Trialing = "trialing";
    public const string Canceled = "canceled";
}
