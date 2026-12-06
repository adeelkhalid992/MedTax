using System.Net.Http.Json;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class CatalogServicesTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public CatalogServicesTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task List_services_returns_demo_catalog()
    {
        var res = await _client.GetAsync("/api/v1/catalog/services");
        res.EnsureSuccessStatusCode();
        var list = await res.Content.ReadFromJsonAsync<CatalogServiceWire[]>();
        Assert.NotNull(list);
        Assert.True(list.Length >= 4);
        Assert.Contains(list, s => s.Name.Contains("consultation", StringComparison.OrdinalIgnoreCase));
    }

    private sealed record CatalogServiceWire(Guid Id, string Name, decimal DefaultRate, string HsCode, byte LineType, int SortOrder);
}