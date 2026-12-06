using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Patients;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class PatientGetByIdTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public PatientGetByIdTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Get_patient_by_id_returns_summary()
    {
        var registerRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Get By Id Patient", "3520212345728", null, "Sindh", "Karachi", null));
        registerRes.EnsureSuccessStatusCode();
        var created = await registerRes.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();
        var mr = created.GetProperty("mrNumber").GetString();

        var getRes = await _client.GetAsync($"/api/v1/patients/{id}");
        getRes.EnsureSuccessStatusCode();
        var dto = await getRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, dto.GetProperty("id").GetGuid());
        Assert.Equal(mr, dto.GetProperty("mrNumber").GetString());
        Assert.Equal("Sindh", dto.GetProperty("province").GetString());

        var missing = await _client.GetAsync($"/api/v1/patients/{Guid.NewGuid()}");
        Assert.Equal(System.Net.HttpStatusCode.NotFound, missing.StatusCode);
    }
}