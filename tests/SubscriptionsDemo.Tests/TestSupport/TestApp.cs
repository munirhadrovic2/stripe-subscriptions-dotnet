using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SubscriptionsDemo.Billing;
using SubscriptionsDemo.Data;

namespace SubscriptionsDemo.Tests.TestSupport;

/// <summary>Runs the real app in memory with its own SQLite file and a fake Stripe gateway.</summary>
public sealed class TestApp : WebApplicationFactory<Program>
{
    public const string WebhookSecret = "whsec_test_secret";

    private readonly string databasePath = Path.Combine(Path.GetTempPath(), $"subscriptions-test-{Guid.NewGuid():N}.db");

    public FakeStripeGateway Stripe { get; } = new();

    public T WithDb<T>(Func<AppDbContext, T> query)
    {
        using var scope = Services.CreateScope();
        return query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={databasePath};Pooling=False");
        builder.UseSetting("Stripe:WebhookSecret", WebhookSecret);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IStripeGateway>();
            services.AddSingleton<IStripeGateway>(Stripe);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(databasePath))
        {
            File.Delete(databasePath);
        }
    }
}

public sealed class FakeStripeGateway : IStripeGateway
{
    public List<CheckoutRequest> CheckoutRequests { get; } = [];

    public Task<string> CreateCheckoutSessionAsync(CheckoutRequest request, CancellationToken cancellationToken = default)
    {
        CheckoutRequests.Add(request);
        return Task.FromResult("https://checkout.stripe.test/session");
    }

    public Task<string> CreatePortalSessionAsync(string customerId, string returnUrl, CancellationToken cancellationToken = default) =>
        Task.FromResult("https://billing.stripe.test/portal");
}
