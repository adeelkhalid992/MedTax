using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Patients;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class PatientRecentListTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public PatientRecentListTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Recent_patients_returns_newest_first()
    {
        var first = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Recent Alpha", "3520212345724", null, "Punjab", "Lahore", null));
        first.EnsureSuccessStatusCode();

        var second = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Recent Beta", "3520212345725", null, "Punjab", "Lahore", null));
        second.EnsureSuccessStatusCode();
        var alphaMr = (await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mrNumber").GetString();
        var betaMr = (await second.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mrNumber").GetString();

        var recentRes = await _client.GetAsync("/api/v1/patients/recent?limit=50");
        recentRes.EnsureSuccessStatusCode();
        var recent = await recentRes.Content.ReadFromJsonAsync<JsonElement>();
        var order = recent.EnumerateArray().Select(e => e.GetProperty("mrNumber").GetString()).ToList();
        var betaIdx = order.IndexOf(betaMr);
        var alphaIdx = order.IndexOf(alphaMr);
        Assert.True(betaIdx >= 0);
        Assert.True(alphaIdx >= 0);
        Assert.True(betaIdx < alphaIdx);
    }

    [Fact]
    public async Task Patient_search_requires_query()
    {
        var emptySearch = await _client.GetAsync("/api/v1/patients?q=");
        emptySearch.EnsureSuccessStatusCode();
        var list = await emptySearch.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, list.GetArrayLength());
    }
}