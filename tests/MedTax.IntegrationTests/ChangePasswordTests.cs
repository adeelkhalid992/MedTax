using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class ChangePasswordTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ChangePasswordTests(WebApplicationFactory<Program> factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Change_password_then_login_with_new_secret()
    {
        await IntegrationAuth.AuthenticateAdminAsync(_client);

        var change = await _client.PutAsJsonAsync("/api/v1/auth/password", new
        {
            currentPassword = "admin",
            newPassword = "MedTax!9",
        });
        change.EnsureSuccessStatusCode();

        _client.DefaultRequestHeaders.Authorization = null;

        var oldLogin = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = "admin",
            password = "admin",
            tenantSlug = "demo-medical",
        });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);

        var newLogin = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = "admin",
            password = "MedTax!9",
            tenantSlug = "demo-medical",
        });
        newLogin.EnsureSuccessStatusCode();
    }
}