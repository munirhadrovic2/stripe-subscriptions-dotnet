using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using SubscriptionsDemo.Billing;
using SubscriptionsDemo.Data;

namespace SubscriptionsDemo.Pages;

public sealed class IndexModel(AppDbContext db, IStripeGateway stripe, IOptions<StripeOptions> options) : PageModel
{
    public IReadOnlyList<Plan> Plans => options.Value.Plans;

    public UserSubscription? CurrentSubscription { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        if (await CurrentUserAsync(cancellationToken) is { } user)
        {
            CurrentSubscription = await db.CurrentSubscriptionAsync(user, cancellationToken);
        }
    }

    public async Task<IActionResult> OnPostSubscribeAsync(string planKey, CancellationToken cancellationToken)
    {
        if (await CurrentUserAsync(cancellationToken) is not { } user)
        {
            return RedirectToPage("/SignIn", new { returnUrl = Url.Page("/Index") });
        }

        if (options.Value.FindByKey(planKey) is not { } plan)
        {
            return BadRequest();
        }

        // Existing subscribers change plans in the Customer Portal instead of starting a
        // second subscription.
        var current = await db.CurrentSubscriptionAsync(user, cancellationToken);
        if (current is { GrantsAccess: true } && user.StripeCustomerId is not null)
        {
            var portalUrl = await stripe.CreatePortalSessionAsync(
                user.StripeCustomerId, AbsolutePageUrl("/Account"), cancellationToken);
            return Redirect(portalUrl);
        }

        var checkoutUrl = await stripe.CreateCheckoutSessionAsync(
            new CheckoutRequest(
                user.Id,
                user.Email,
                user.StripeCustomerId,
                plan.PriceId,
                SuccessUrl: AbsolutePageUrl("/CheckoutSuccess"),
                CancelUrl: AbsolutePageUrl("/Index")),
            cancellationToken);

        return Redirect(checkoutUrl);
    }

    private async Task<AppUser?> CurrentUserAsync(CancellationToken cancellationToken) =>
        User.GetUserId() is { } id ? await db.Users.FindAsync([id], cancellationToken) : null;

    private string AbsolutePageUrl(string page) =>
        Url.Page(page, pageHandler: null, values: null, protocol: Request.Scheme)
        ?? throw new InvalidOperationException($"Cannot build URL for {page}.");
}
