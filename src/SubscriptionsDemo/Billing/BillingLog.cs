namespace SubscriptionsDemo.Billing;

/// <summary>Source-generated, allocation-free log messages for billing.</summary>
internal static partial class BillingLog
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "Rejected Stripe webhook: {Reason}")]
    public static partial void WebhookRejected(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "Stripe event {EventId} ({EventType}): {Result}")]
    public static partial void WebhookHandled(ILogger logger, string eventId, string eventType, SyncResult result);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Checkout {EventId} references unknown user {UserId}")]
    public static partial void UnknownUser(ILogger logger, string eventId, int userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "User {UserId} already has customer {ExistingCustomerId}; ignoring {NewCustomerId} from {EventId}")]
    public static partial void CustomerMismatch(ILogger logger, int userId, string existingCustomerId, string newCustomerId, string eventId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Skipping stale event {EventId} for subscription {SubscriptionId}")]
    public static partial void StaleEvent(ILogger logger, string eventId, string subscriptionId);
}
