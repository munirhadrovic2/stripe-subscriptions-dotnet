using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Stripe;

namespace SubscriptionsDemo.Tests.TestSupport;

/// <summary>Builds Stripe webhook payloads shaped like the real ones, and signs them.</summary>
internal static class StripeEvents
{
    public static string CheckoutCompleted(
        string eventId = "evt_checkout_1",
        int userId = 1,
        string customerId = "cus_123",
        string subscriptionId = "sub_123",
        string mode = "subscription",
        long created = 1_764_000_000) =>
        Envelope(eventId, "checkout.session.completed", created, new
        {
            id = "cs_test_123",
            @object = "checkout.session",
            mode,
            client_reference_id = userId.ToString(CultureInfo.InvariantCulture),
            customer = customerId,
            subscription = subscriptionId,
        });

    public static string SubscriptionUpdated(
        string eventId = "evt_sub_1",
        string type = "customer.subscription.updated",
        string subscriptionId = "sub_123",
        string customerId = "cus_123",
        string priceId = "price_pro",
        string status = "active",
        bool cancelAtPeriodEnd = false,
        long currentPeriodEnd = 1_766_600_000,
        long created = 1_764_000_100) =>
        Envelope(eventId, type, created, new
        {
            id = subscriptionId,
            @object = "subscription",
            customer = customerId,
            status,
            cancel_at_period_end = cancelAtPeriodEnd,
            items = new
            {
                @object = "list",
                has_more = false,
                url = "/v1/subscription_items",
                data = new[]
                {
                    new
                    {
                        id = "si_123",
                        @object = "subscription_item",
                        current_period_end = currentPeriodEnd,
                        price = new { id = priceId, @object = "price" },
                    },
                },
            },
        });

    public static string Unhandled(string eventId = "evt_invoice_1") =>
        Envelope(eventId, "invoice.paid", 1_764_000_200, new { id = "in_123", @object = "invoice" });

    public static Event Parse(string json) => EventUtility.ParseEvent(json, throwOnApiVersionMismatch: false);

    /// <summary>Produces a Stripe-Signature header exactly the way Stripe computes it.</summary>
    public static string Sign(string payload, string secret, DateTimeOffset? at = null)
    {
        var timestamp = (at ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{timestamp}.{payload}"));
        return $"t={timestamp},v1={Convert.ToHexStringLower(hash)}";
    }

    private static string Envelope(string eventId, string type, long created, object dataObject) =>
        JsonSerializer.Serialize(new
        {
            id = eventId,
            @object = "event",
            api_version = StripeConfiguration.ApiVersion,
            created,
            livemode = false,
            pending_webhooks = 1,
            type,
            data = new { @object = dataObject },
        });
}
