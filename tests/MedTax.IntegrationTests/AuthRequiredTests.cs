using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class AuthRequiredTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public AuthRequiredTests(WebApplicationFactory<Program> factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Patients_returns_401_without_bearer_token()
    {
        var res = await _client.GetAsync("/api/v1/patients?q=ab");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Login_then_patients_succeeds()
    {
        await IntegrationAuth.AuthenticateAdminAsync(_client);
        var res = await _client.GetAsync("/api/v1/patients?q=ab");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }
}