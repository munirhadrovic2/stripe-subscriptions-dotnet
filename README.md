# Stripe Subscriptions for ASP.NET Core

A small, production-minded example of **recurring billing with Stripe in ASP.NET Core (.NET 10)**:
hosted Checkout, the Customer Portal, and webhooks that keep the app's database in sync with Stripe
safely, even when events arrive twice or out of order.

![CI](https://github.com/munirhadrovic2/stripe-subscriptions-dotnet/actions/workflows/ci.yml/badge.svg)

## What it shows

- **Stripe Checkout** for subscriptions, reusing the Stripe customer for returning users
- **Customer Portal** for plan changes, card updates, invoices and cancellation, so there's no custom billing UI to maintain
- **Webhooks as the source of truth.** Access is granted only after Stripe confirms it, never from the success redirect.
- **Signature verification** on every webhook, with Stripe's replay window
- **Idempotency**: Stripe retries deliveries, and each event is applied exactly once, including concurrent duplicates
- **Out-of-order safety**: an older event can't overwrite newer subscription state, and a subscription event that arrives before the checkout event still reaches the right user
- **Clean boundaries**: Stripe's SDK is used only in `Billing/`; the rest of the app works with plain records
- **25 automated tests**: unit tests plus full-pipeline webhook tests with real Stripe-style signatures, no network needed

## How it works

```mermaid
sequenceDiagram
    participant U as User
    participant A as ASP.NET Core app
    participant S as Stripe
    U->>A: Choose plan
    A->>S: Create Checkout Session (client_reference_id = user id)
    A-->>U: Redirect to Stripe Checkout
    U->>S: Pay (test card)
    S-->>U: Redirect to /CheckoutSuccess
    S->>A: POST /webhooks/stripe (signed)
    A->>A: Verify signature → map event → apply once → save
    U->>A: Account page shows active plan
```

| Stripe event | What the app does |
|---|---|
| `checkout.session.completed` | Links the Stripe customer to the user |
| `customer.subscription.created` / `updated` / `deleted` | Upserts the local subscription: price, status, renewal date, cancel-at-period-end |
| anything else | Acknowledged with `200 OK` so Stripe stops retrying |

## Project structure

```
src/SubscriptionsDemo/
  Billing/
    IStripeGateway.cs            # the only interface that talks to the Stripe API
    StripeGateway.cs             # Checkout + Customer Portal sessions
    StripeWebhookEndpoint.cs     # verifies signatures, hands events to the sync service
    StripeEventMapper.cs         # Stripe SDK types → plain BillingEvent records
    SubscriptionSyncService.cs   # idempotent, order-safe database updates
    StripeOptions.cs             # keys and plan catalog from configuration
  Data/                          # EF Core entities and DbContext (SQLite)
  Pages/                         # Pricing, Account, Sign in, Checkout success
tests/SubscriptionsDemo.Tests/
  StripeEventMapperTests.cs
  SubscriptionSyncServiceTests.cs
  WebhookEndpointTests.cs        # runs the real app in memory with signed payloads
  PagesTests.cs
```

## Run it locally

**You need:** the [.NET 10 SDK](https://dotnet.microsoft.com/download), a free Stripe account in **test mode**, and the [Stripe CLI](https://docs.stripe.com/stripe-cli).

1. **Create two recurring prices** in the Stripe dashboard (test mode → Product catalog), for example Basic at $9/month and Pro at $29/month. Copy their `price_...` IDs into `src/SubscriptionsDemo/appsettings.json`.

2. **Store your test secret key** outside git:
   ```bash
   cd src/SubscriptionsDemo
   dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."
   ```

3. **Forward webhooks** to your machine and store the signing secret it prints:
   ```bash
   stripe listen --forward-to http://localhost:5171/webhooks/stripe
   dotnet user-secrets set "Stripe:WebhookSecret" "whsec_..."
   ```

4. **Enable the Customer Portal** once in the dashboard (Settings → Billing → Customer portal).

5. **Run the app:**
   ```bash
   dotnet run --launch-profile http
   ```
   Open http://localhost:5171, sign in with any email, choose a plan, and pay with test card
   `4242 4242 4242 4242`, any future date and any CVC.

## Run the tests

```bash
dotnet test
```

The tests use a fake Stripe gateway and locally signed webhook payloads, so they don't need Stripe keys or network access.

## Taking it to production

This is a focused demo. In a real product you would also:

- replace the demo email sign-in with ASP.NET Core Identity, Entra ID, Auth0 or similar
- use EF Core migrations and SQL Server or PostgreSQL instead of `EnsureCreated` and SQLite
- register the webhook endpoint in the Stripe dashboard with only the events listed above
- process webhooks from a queue if handlers become slow (Stripe expects a response within seconds)
- add monitoring and alerts for rejected or failing webhook deliveries
- handle `invoice.payment_failed` to email customers before access lapses

## License

MIT
