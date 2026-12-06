using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class OutletAdminTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public OutletAdminTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Admin_can_create_and_list_outlet()
    {
        var name = $"Ward{Guid.NewGuid():N}"[..10];
        var create = await _client.PostAsJsonAsync("/api/v1/outlets", new { name });
        create.EnsureSuccessStatusCode();

        var list = await _client.GetAsync("/api/v1/outlets?includeInactive=true");
        list.EnsureSuccessStatusCode();
        var outlets = await list.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(outlets.EnumerateArray(), o => o.GetProperty("name").GetString() == name);
    }

    [Fact]
    public async Task Cannot_deactivate_last_active_outlet()
    {
        var active = await _client.GetAsync("/api/v1/outlets");
        active.EnsureSuccessStatusCode();
        var only = (await active.Content.ReadFromJsonAsync<JsonElement>())[0];
        var id = only.GetProperty("id").GetGuid();

        while (true)
        {
            var adminList = await _client.GetAsync("/api/v1/outlets?includeInactive=true");
            adminList.EnsureSuccessStatusCode();
            var outlets = await adminList.Content.ReadFromJsonAsync<JsonElement>();
            var activeCount = outlets.EnumerateArray().Count(o => o.GetProperty("isActive").GetBoolean());
            if (activeCount <= 1)
                break;
            var extra = outlets.EnumerateArray().First(o =>
                o.GetProperty("isActive").GetBoolean() && o.GetProperty("id").GetGuid() != id);
            await _client.PutAsJsonAsync($"/api/v1/outlets/{extra.GetProperty("id").GetGuid()}", new
            {
                name = extra.GetProperty("name").GetString(),
                isActive = false,
            });
        }

        var deactivate = await _client.PutAsJsonAsync($"/api/v1/outlets/{id}", new
        {
            name = only.GetProperty("name").GetString(),
            isActive = false,
        });
        Assert.Equal(HttpStatusCode.Conflict, deactivate.StatusCode);
    }
}