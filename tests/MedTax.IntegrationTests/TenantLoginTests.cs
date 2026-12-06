using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class TenantLoginTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public TenantLoginTests(WebApplicationFactory<Program> factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Login_with_valid_tenant_user_returns_token()
    {
        var res = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = "admin",
            password = "admin",
            tenantSlug = "demo-medical",
        });
        res.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Login_with_bad_password_is_unauthorized()
    {
        var res = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = "admin",
            password = "wrong",
            tenantSlug = "demo-medical",
        });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Login_with_unknown_tenant_is_unauthorized()
    {
        var res = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = "admin",
            password = "admin",
            tenantSlug = "no-such-tenant",
        });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }
}