using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace MedTax.IntegrationTests;

public sealed class CnicAtRestTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly WebApplicationFactory<Program> _factory;

    public CnicAtRestTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Patient_cnic_stored_encrypted_in_memory_repository()
    {
        var res = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Cipher Test", "3520212345678", null, "Punjab", "Lahore", null));
        res.EnsureSuccessStatusCode();
        var id = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var repo = _factory.Services.GetRequiredService<InMemoryPatientRepository>();
        var cipher = repo.GetStoredCnicCipher(id);
        Assert.NotNull(cipher);
        Assert.True(cipher!.Length > 13);
        Assert.NotEqual(
            System.Text.Encoding.UTF8.GetBytes("3520212345678"),
            cipher.AsSpan(0, Math.Min(cipher.Length, 13)).ToArray());
    }
}