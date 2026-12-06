using System.Net.Http.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace MedTax.IntegrationTests;

public sealed class FbrTokenAtRestTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly WebApplicationFactory<Program> _factory;

    public FbrTokenAtRestTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Upsert_fbr_sandbox_token_stores_encrypted_blob()
    {
        const string token = "sandbox-bearer-test-token-xyz";
        var res = await _client.PutAsJsonAsync("/api/v1/settings/fbr-sandbox-token", new { token });
        res.EnsureSuccessStatusCode();

        var repo = Assert.IsType<InMemoryTenantRepository>(
            _factory.Services.GetRequiredService<ITenantRepository>());
        var cipher = repo.GetEncryptedSandboxToken();
        Assert.NotNull(cipher);
        Assert.True(cipher!.Length > token.Length);

        var record = await repo.GetAsync(InMemorySeed.DemoTenantId, CancellationToken.None);
        Assert.NotNull(record);
        Assert.Equal(token, record!.FbrBearerTokenSandbox);

        var statusRes = await _client.GetAsync("/api/v1/settings/fbr-sandbox");
        statusRes.EnsureSuccessStatusCode();
        var status = await statusRes.Content.ReadFromJsonAsync<FbrSandboxWire>();
        Assert.NotNull(status);
        Assert.True(status.UseSandbox);
        Assert.True(status.SandboxTokenReady);
    }

    private sealed record FbrSandboxWire(bool UseSandbox, bool SandboxTokenReady);

    [Fact]
    public async Task Upsert_fbr_production_token_and_environment_toggle()
    {
        const string prod = "production-bearer-test-token-abc";
        var putProd = await _client.PutAsJsonAsync("/api/v1/settings/fbr-production-token", new { token = prod });
        putProd.EnsureSuccessStatusCode();

        var repo = Assert.IsType<InMemoryTenantRepository>(
            _factory.Services.GetRequiredService<ITenantRepository>());
        Assert.NotNull(repo.GetEncryptedProductionToken());

        var record = await repo.GetAsync(InMemorySeed.DemoTenantId, CancellationToken.None);
        Assert.Equal(prod, record!.FbrBearerTokenProduction);

        var settingsRes = await _client.GetAsync("/api/v1/settings/fbr");
        var settings = await settingsRes.Content.ReadFromJsonAsync<FbrSettingsWire>();
        Assert.NotNull(settings);
        Assert.True(settings.ProductionTokenReady);

        var envRes = await _client.PutAsJsonAsync("/api/v1/settings/fbr-environment", new { useSandbox = false });
        envRes.EnsureSuccessStatusCode();

        record = await repo.GetAsync(InMemorySeed.DemoTenantId, CancellationToken.None);
        Assert.False(record!.UseSandbox);
    }

    private sealed record FbrSettingsWire(bool UseSandbox, bool SandboxTokenReady, bool ProductionTokenReady);
}