using System.Net.Http.Json;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class CatalogCrudTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public CatalogCrudTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Create_and_update_catalog_service()
    {
        var createRes = await _client.PostAsJsonAsync("/api/v1/catalog/services", new
        {
            name = "Physiotherapy session",
            defaultRate = 1800m,
            hsCode = "998314",
            lineType = (byte)1,
            sortOrder = 45,
            isActive = true,
        });
        createRes.EnsureSuccessStatusCode();
        var created = await createRes.Content.ReadFromJsonAsync<CatalogServiceWire>();
        Assert.NotNull(created);
        Assert.Equal("Physiotherapy session", created.Name);

        var updateRes = await _client.PutAsJsonAsync($"/api/v1/catalog/services/{created.Id}", new
        {
            name = "Physiotherapy session",
            defaultRate = 2000m,
            hsCode = "998314",
            lineType = (byte)1,
            sortOrder = 45,
            isActive = true,
        });
        updateRes.EnsureSuccessStatusCode();
        var updated = await updateRes.Content.ReadFromJsonAsync<CatalogServiceWire>();
        Assert.Equal(2000m, updated!.DefaultRate);

        var listRes = await _client.GetAsync("/api/v1/catalog/services?includeInactive=true");
        listRes.EnsureSuccessStatusCode();
        var list = await listRes.Content.ReadFromJsonAsync<CatalogServiceWire[]>();
        Assert.Contains(list!, s => s.Id == created.Id);
    }

    private sealed record CatalogServiceWire(
        Guid Id,
        string Name,
        decimal DefaultRate,
        string HsCode,
        byte LineType,
        int SortOrder,
        bool IsActive);
}