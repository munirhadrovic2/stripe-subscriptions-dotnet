using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using SubscriptionsDemo.Billing;
using SubscriptionsDemo.Data;

namespace SubscriptionsDemo.Pages;

public sealed class AccountModel(AppDbContext db, IStripeGateway stripe, IOptions<StripeOptions> options) : PageModel
{
    public AppUser? CurrentUser { get; private set; }

    public UserSubscription? Subscription { get; private set; }

    public Plan? Plan { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        CurrentUser = await LoadUserAsync(cancellationToken);
        if (CurrentUser is null)
        {
            return RedirectToPage("/SignIn");
        }

        Subscription = await db.CurrentSubscriptionAsync(CurrentUser, cancellationToken);
        Plan = Subscription is null ? null : options.Value.FindByPriceId(Subscription.PriceId);
        return Page();
    }

    public async Task<IActionResult> OnPostManageBillingAsync(CancellationToken cancellationToken)
    {
        var user = await LoadUserAsync(cancellationToken);
        if (user?.StripeCustomerId is null)
        {
            return RedirectToPage("/Index");
        }

        var returnUrl = Url.Page("/Account", pageHandler: null, values: null, protocol: Request.Scheme)!;
        return Redirect(await stripe.CreatePortalSessionAsync(user.StripeCustomerId, returnUrl, cancellationToken));
    }

    private async Task<AppUser?> LoadUserAsync(CancellationToken cancellationToken) =>
        User.GetUserId() is { } id ? await db.Users.FindAsync([id], cancellationToken) : null;
}
