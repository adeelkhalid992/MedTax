using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class TenantUsersAdminTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public TenantUsersAdminTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task List_users_includes_admin()
    {
        var res = await _client.GetAsync("/api/v1/users?includeInactive=true");
        res.EnsureSuccessStatusCode();
        var users = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(users.GetArrayLength() >= 1);
        Assert.Contains(users.EnumerateArray(), u => u.GetProperty("username").GetString() == "admin");
    }

    [Fact]
    public async Task Create_user_then_login()
    {
        var name = $"clerk{Guid.NewGuid():N}"[..12];
        var create = await _client.PostAsJsonAsync("/api/v1/users", new
        {
            username = name,
            password = "MedTax!9",
            role = "Admin",
            defaultOutletId = Guid.Empty,
        });
        create.EnsureSuccessStatusCode();

        _client.DefaultRequestHeaders.Authorization = null;
        var login = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = name,
            password = "MedTax!9",
            tenantSlug = "demo-medical",
        });
        login.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Cannot_deactivate_self()
    {
        var list = await _client.GetAsync("/api/v1/users?includeInactive=true");
        list.EnsureSuccessStatusCode();
        var users = await list.Content.ReadFromJsonAsync<JsonElement>();
        var admin = users.EnumerateArray().First(u => u.GetProperty("username").GetString() == "admin");
        var adminId = admin.GetProperty("id").GetGuid();

        var deactivate = await _client.PutAsJsonAsync($"/api/v1/users/{adminId}", new
        {
            role = "Admin",
            defaultOutletId = Guid.Empty,
            isActive = false,
            newPassword = (string?)null,
        });
        Assert.Equal(HttpStatusCode.Conflict, deactivate.StatusCode);
    }
}