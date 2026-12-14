using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Patients;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class GeoReferenceTests : IClassFixture<MedTaxWebApplicationFactory>
{
    private readonly HttpClient _client;

    public GeoReferenceTests(MedTaxWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Provinces_and_Punjab_districts_are_available()
    {
        var provinces = await _client.GetFromJsonAsync<JsonElement>("/api/v1/reference/provinces");
        Assert.True(provinces.GetArrayLength() >= 7);

        var districts = await _client.GetFromJsonAsync<JsonElement>(
            "/api/v1/reference/provinces/Punjab/districts");
        var names = districts.EnumerateArray().Select(d => d.GetProperty("name").GetString()).ToList();
        Assert.Contains("Lahore", names);
    }

    [Fact]
    public async Task Register_patient_rejects_invalid_district_for_province()
    {
        var res = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Geo Test", null, null, "Sindh", "Lahore", null));
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, res.StatusCode);
    }
}