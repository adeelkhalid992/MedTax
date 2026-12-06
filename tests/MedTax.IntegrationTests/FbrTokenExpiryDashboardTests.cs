using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class FbrTokenExpiryDashboardTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public FbrTokenExpiryDashboardTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Dashboard_flags_token_expiring_soon_for_active_environment()
    {
        var soon = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(14);
        var put = await _client.PutAsJsonAsync("/api/v1/settings/fbr-sandbox-token", new { token = "expiry-test-token", expiresAt = soon });
        put.EnsureSuccessStatusCode();

        var dashboardRes = await _client.GetAsync("/api/v1/reports/dashboard");
        dashboardRes.EnsureSuccessStatusCode();
        var dashboard = await dashboardRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("expiring_soon", dashboard.GetProperty("fbrTokenAlert").GetString());
        Assert.Equal(soon, DateOnly.Parse(dashboard.GetProperty("fbrActiveTokenExpiresAt").GetString()!));
    }
}