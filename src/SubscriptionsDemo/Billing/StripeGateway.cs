using System.Globalization;
using Microsoft.Extensions.Options;
using Stripe;
using CheckoutSessionCreateOptions = Stripe.Checkout.SessionCreateOptions;
using CheckoutSessionLineItemOptions = Stripe.Checkout.SessionLineItemOptions;
using CheckoutSessionService = Stripe.Checkout.SessionService;
using PortalSessionCreateOptions = Stripe.BillingPortal.SessionCreateOptions;
using PortalSessionService = Stripe.BillingPortal.SessionService;

namespace SubscriptionsDemo.Billing;

public sealed class StripeGateway(IOptions<StripeOptions> options) : IStripeGateway
{
    private readonly Lazy<IStripeClient> client = new(() => CreateClient(options.Value));

    public async Task<string> CreateCheckoutSessionAsync(CheckoutRequest request, CancellationToken cancellationToken = default)
    {
        var sessionOptions = new CheckoutSessionCreateOptions
        {
            Mode = "subscription",
            LineItems = [new CheckoutSessionLineItemOptions { Price = request.PriceId, Quantity = 1 }],
            SuccessUrl = request.SuccessUrl,
            CancelUrl = request.CancelUrl,
            // Lets the webhook link the new Stripe customer back to our user.
            ClientReferenceId = request.UserId.ToString(CultureInfo.InvariantCulture),
            AllowPromotionCodes = true,
        };

        // Reuse the Stripe customer for returning users so they never end up with duplicates.
        if (request.ExistingCustomerId is not null)
        {
            sessionOptions.Customer = request.ExistingCustomerId;
        }
        else
        {
            sessionOptions.CustomerEmail = request.Email;
        }

        var session = await new CheckoutSessionService(client.Value)
            .CreateAsync(sessionOptions, cancellationToken: cancellationToken);

        return session.Url;
    }

    public async Task<string> CreatePortalSessionAsync(string customerId, string returnUrl, CancellationToken cancellationToken = default)
    {
        var session = await new PortalSessionService(client.Value).CreateAsync(
            new PortalSessionCreateOptions { Customer = customerId, ReturnUrl = returnUrl },
            cancellationToken: cancellationToken);

        return session.Url;
    }

    private static StripeClient CreateClient(StripeOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.SecretKey))
        {
            throw new InvalidOperationException(
                "Stripe:SecretKey is not configured. Set it with 'dotnet user-secrets set Stripe:SecretKey sk_test_...'.");
        }

        return new StripeClient(options.SecretKey);
    }
}
