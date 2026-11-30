namespace SubscriptionsDemo.Billing;

/// <summary>
/// The only place the app calls the Stripe API. Kept behind an interface so pages and
/// tests never depend on the network.
/// </summary>
public interface IStripeGateway
{
    /// <summary>Creates a hosted Checkout session for a subscription and returns its URL.</summary>
    Task<string> CreateCheckoutSessionAsync(CheckoutRequest request, CancellationToken cancellationToken = default);

    /// <summary>Creates a Customer Portal session (change plan, update card, cancel) and returns its URL.</summary>
    Task<string> CreatePortalSessionAsync(string customerId, string returnUrl, CancellationToken cancellationToken = default);
}

public sealed record CheckoutRequest(
    int UserId,
    string Email,
    string? ExistingCustomerId,
    string PriceId,
    string SuccessUrl,
    string CancelUrl);
