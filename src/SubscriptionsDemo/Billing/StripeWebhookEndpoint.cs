using Microsoft.Extensions.Options;
using Stripe;

namespace SubscriptionsDemo.Billing;

public static class StripeWebhookEndpoint
{
    public const string Route = "/webhooks/stripe";

    public static IEndpointRouteBuilder MapStripeWebhook(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(Route, HandleAsync).DisableAntiforgery();
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(
        HttpRequest request,
        IOptions<StripeOptions> options,
        SubscriptionSyncService sync,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger(typeof(StripeWebhookEndpoint));

        string? signature = request.Headers["Stripe-Signature"];
        if (string.IsNullOrEmpty(signature))
        {
            BillingLog.WebhookRejected(logger, "missing Stripe-Signature header");
            return Results.BadRequest();
        }

        // The signature is computed over the exact raw body, so read it before any parsing.
        using var reader = new StreamReader(request.Body);
        var payload = await reader.ReadToEndAsync(cancellationToken);

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(
                payload,
                signature,
                options.Value.WebhookSecret,
                // Events keep the API version of the endpoint that created them; the mapper
                // only reads stable fields, so don't reject events from an older version.
                throwOnApiVersionMismatch: false);
        }
        catch (StripeException ex)
        {
            BillingLog.WebhookRejected(logger, ex.Message);
            return Results.BadRequest();
        }

        var billingEvent = StripeEventMapper.Map(stripeEvent);
        if (billingEvent is null)
        {
            // Acknowledge events we don't use so Stripe stops retrying them.
            return Results.Ok();
        }

        var result = await sync.ApplyAsync(billingEvent, cancellationToken);
        BillingLog.WebhookHandled(logger, stripeEvent.Id, stripeEvent.Type, result);

        return Results.Ok();
    }
}
