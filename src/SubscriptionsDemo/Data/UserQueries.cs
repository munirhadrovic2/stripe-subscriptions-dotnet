using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace SubscriptionsDemo.Data;

public static class UserQueries
{
    public static int? GetUserId(this ClaimsPrincipal principal) =>
        int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            ? id
            : null;

    /// <summary>The user's most recently updated subscription, or null if they never subscribed.</summary>
    public static Task<UserSubscription?> CurrentSubscriptionAsync(
        this AppDbContext db, AppUser user, CancellationToken cancellationToken = default) =>
        user.StripeCustomerId is null
            ? Task.FromResult<UserSubscription?>(null)
            : db.Subscriptions
                .Where(s => s.StripeCustomerId == user.StripeCustomerId)
                .OrderByDescending(s => s.LastEventAt)
                .FirstOrDefaultAsync(cancellationToken);
}
