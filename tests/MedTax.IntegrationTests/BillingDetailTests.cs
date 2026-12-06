using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class BillingDetailTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public BillingDetailTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Get_billing_returns_patient_and_lines()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Detail Patient", "3520212345696", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            DateOnly.FromDateTime(DateTime.UtcNow),
            [
                new CreateBillingLineDto("X-Ray", 1, 1200m, "998314"),
                new CreateBillingLineDto("Consultation", 1, 2000m, "998314"),
            ],
            SubmitToFbr: false));
        billingRes.EnsureSuccessStatusCode();
        var billingId = (await billingRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var detailRes = await _client.GetAsync($"/api/v1/billings/{billingId}");
        detailRes.EnsureSuccessStatusCode();
        var detail = await detailRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Detail Patient", detail.GetProperty("patientName").GetString());
        var lineNames = detail.GetProperty("lines").EnumerateArray()
            .Select(e => e.GetProperty("description").GetString())
            .ToHashSet();
        Assert.Equal(2, lineNames.Count);
        Assert.Contains("X-Ray", lineNames);
        Assert.Contains("Consultation", lineNames);
    }
}