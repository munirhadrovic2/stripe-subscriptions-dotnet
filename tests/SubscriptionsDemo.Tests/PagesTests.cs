using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using SubscriptionsDemo.Tests.TestSupport;

namespace SubscriptionsDemo.Tests;

public sealed class PagesTests : IDisposable
{
    private readonly TestApp app = new();

    [Fact]
    public async Task Pricing_page_lists_the_configured_plans()
    {
        using var client = app.CreateClient();

        var html = await client.GetStringAsync(new Uri("/", UriKind.Relative));

        Assert.Contains("Basic", html, StringComparison.Ordinal);
        Assert.Contains("Pro", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Account_page_requires_sign_in()
    {
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var response = await client.GetAsync(new Uri("/Account", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/SignIn", response.Headers.Location?.PathAndQuery, StringComparison.Ordinal);
    }

    public void Dispose() => app.Dispose();
}
