using Microsoft.EntityFrameworkCore;
using SubscriptionsDemo.Data;

namespace SubscriptionsDemo.Billing;

public enum SyncResult
{
    Applied,
    /// <summary>The event was already processed (Stripe retries deliveries).</summary>
    Duplicate,
    /// <summary>A newer event for the same subscription was already applied.</summary>
    Stale,
    /// <summary>The event refers to something this app doesn't know about.</summary>
    Ignored,
}

/// <summary>
/// Applies billing events to the local database. Safe to call with duplicated and
/// out-of-order events, which Stripe explicitly allows.
/// </summary>
public sealed class SubscriptionSyncService(AppDbContext db, TimeProvider clock, ILogger<SubscriptionSyncService> logger)
{
    public async Task<SyncResult> ApplyAsync(BillingEvent billingEvent, CancellationToken cancellationToken = default)
    {
        if (await db.ProcessedWebhookEvents.AnyAsync(e => e.EventId == billingEvent.EventId, cancellationToken))
        {
            return SyncResult.Duplicate;
        }

        var result = billingEvent switch
        {
            CheckoutCompleted checkout => await ApplyCheckoutAsync(checkout, cancellationToken),
            SubscriptionChanged change => await ApplySubscriptionAsync(change, cancellationToken),
            _ => SyncResult.Ignored,
        };

        db.ProcessedWebhookEvents.Add(new ProcessedWebhookEvent
        {
            EventId = billingEvent.EventId,
            ProcessedAt = clock.GetUtcNow(),
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return result;
        }
        catch (DbUpdateException)
        {
            // Two deliveries of the same event can race. If the other one already recorded the
            // event, its changes are saved and this one is a duplicate; otherwise it's a real error.
            db.ChangeTracker.Clear();
            if (await db.ProcessedWebhookEvents.AnyAsync(e => e.EventId == billingEvent.EventId, cancellationToken))
            {
                return SyncResult.Duplicate;
            }

            throw;
        }
    }

    private async Task<SyncResult> ApplyCheckoutAsync(CheckoutCompleted checkout, CancellationToken cancellationToken)
    {
        var user = await db.Users.FindAsync([checkout.UserId], cancellationToken);
        if (user is null)
        {
            BillingLog.UnknownUser(logger, checkout.EventId, checkout.UserId);
            return SyncResult.Ignored;
        }

        if (user.StripeCustomerId is not null && user.StripeCustomerId != checkout.CustomerId)
        {
            BillingLog.CustomerMismatch(logger, user.Id, user.StripeCustomerId, checkout.CustomerId, checkout.EventId);
            return SyncResult.Ignored;
        }

        user.StripeCustomerId = checkout.CustomerId;
        return SyncResult.Applied;
    }

    private async Task<SyncResult> ApplySubscriptionAsync(SubscriptionChanged change, CancellationToken cancellationToken)
    {
        var subscription = await db.Subscriptions
            .SingleOrDefaultAsync(s => s.StripeSubscriptionId == change.SubscriptionId, cancellationToken);

        if (subscription is null)
        {
            subscription = new UserSubscription
            {
                StripeSubscriptionId = change.SubscriptionId,
                StripeCustomerId = change.CustomerId,
                PriceId = change.PriceId,
                Status = change.Status,
            };
            db.Subscriptions.Add(subscription);
        }
        else if (change.OccurredAt < subscription.LastEventAt)
        {
            BillingLog.StaleEvent(logger, change.EventId, change.SubscriptionId);
            return SyncResult.Stale;
        }

        subscription.PriceId = change.PriceId;
        subscription.Status = change.Status;
        subscription.CancelAtPeriodEnd = change.CancelAtPeriodEnd;
        subscription.CurrentPeriodEnd = change.CurrentPeriodEnd;
        subscription.LastEventAt = change.OccurredAt;

        return SyncResult.Applied;
    }
}
