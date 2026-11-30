namespace SubscriptionsDemo.Billing;

public sealed class StripeOptions
{
    public const string SectionName = "Stripe";

    /// <summary>Secret API key (sk_test_...). Keep it in user secrets or environment variables, never in git.</summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>Webhook signing secret (whsec_...) from the Stripe dashboard or <c>stripe listen</c>.</summary>
    public string WebhookSecret { get; set; } = string.Empty;

    public List<Plan> Plans { get; set; } = [];

    public Plan? FindByKey(string key) =>
        Plans.FirstOrDefault(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase));

    public Plan? FindByPriceId(string priceId) =>
        Plans.FirstOrDefault(p => p.PriceId == priceId);
}

public sealed class Plan
{
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>Recurring Stripe Price ID (price_...).</summary>
    public string PriceId { get; set; } = string.Empty;

    /// <summary>Display-only price text, e.g. "$9 / month". Stripe stays the source of truth for amounts.</summary>
    public string DisplayPrice { get; set; } = string.Empty;

    public List<string> Features { get; set; } = [];
}
