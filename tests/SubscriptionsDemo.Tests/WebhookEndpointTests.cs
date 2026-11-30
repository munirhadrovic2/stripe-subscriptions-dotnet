using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SubscriptionsDemo.Billing;
using SubscriptionsDemo.Tests.TestSupport;

namespace SubscriptionsDemo.Tests;

public sealed class WebhookEndpointTests : IDisposable
{
    private readonly TestApp app = new();

    [Fact]
    public async Task Rejects_requests_without_a_signature()
    {
        using var response = await PostAsync(StripeEvents.SubscriptionUpdated(), signature: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Rejects_requests_signed_with_the_wrong_secret()
    {
        var payload = StripeEvents.SubscriptionUpdated();

        using var response = await PostAsync(payload, StripeEvents.Sign(payload, "whsec_attacker"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, app.WithDb(db => db.Subscriptions.Count()));
    }

    [Fact]
    public async Task Rejects_replayed_signatures_older_than_the_tolerance()
    {
        var payload = StripeEvents.SubscriptionUpdated();

        using var response = await PostAsync(payload, StripeEvents.Sign(payload, TestApp.WebhookSecret, DateTimeOffset.UtcNow.AddHours(-1)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Rejects_payloads_modified_after_signing()
    {
        var signature = StripeEvents.Sign(StripeEvents.SubscriptionUpdated(status: "canceled"), TestApp.WebhookSecret);

        using var response = await PostAsync(StripeEvents.SubscriptionUpdated(status: "active"), signature);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Applies_a_correctly_signed_event()
    {
        var payload = StripeEvents.SubscriptionUpdated(subscriptionId: "sub_X", status: "active");

        using var response = await PostAsync(payload, StripeEvents.Sign(payload, TestApp.WebhookSecret));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var subscription = app.WithDb(db => db.Subscriptions.AsNoTracking().Single());
        Assert.Equal("sub_X", subscription.StripeSubscriptionId);
        Assert.True(subscription.GrantsAccess);
    }

    [Fact]
    public async Task Stripe_retries_of_the_same_event_are_processed_once()
    {
        var payload = StripeEvents.SubscriptionUpdated(eventId: "evt_retry");

        for (var attempt = 0; attempt < 3; attempt++)
        {
            using var response = await PostAsync(payload, StripeEvents.Sign(payload, TestApp.WebhookSecret));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        Assert.Equal(1, app.WithDb(db => db.ProcessedWebhookEvents.Count()));
    }

    [Fact]
    public async Task Acknowledges_event_types_the_app_does_not_use()
    {
        var payload = StripeEvents.Unhandled();

        using var response = await PostAsync(payload, StripeEvents.Sign(payload, TestApp.WebhookSecret));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    public void Dispose() => app.Dispose();

    private async Task<HttpResponseMessage> PostAsync(string payload, string? signature)
    {
        using var client = app.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, StripeWebhookEndpoint.Route)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        if (signature is not null)
        {
            request.Headers.Add("Stripe-Signature", signature);
        }

        return await client.SendAsync(request);
    }
}
