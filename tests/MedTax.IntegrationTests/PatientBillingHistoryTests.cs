using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class PatientBillingHistoryTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public PatientBillingHistoryTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Get_patient_billings_returns_recent_invoices_newest_first()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "History Patient", "3520212345729", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var earlier = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2));
        var later = DateOnly.FromDateTime(DateTime.UtcNow);

        await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            earlier,
            [new CreateBillingLineDto("Visit A", 1, 800m, "998314")],
            SubmitToFbr: false,
            SubmitToProvincial: false));

        await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            later,
            [new CreateBillingLineDto("Visit B", 1, 900m, "998314")],
            SubmitToFbr: false,
            SubmitToProvincial: false));

        var historyRes = await _client.GetAsync($"/api/v1/patients/{patientId}/billings?limit=10");
        historyRes.EnsureSuccessStatusCode();
        var rows = await historyRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, rows.GetArrayLength());
        Assert.Equal(later.ToString("yyyy-MM-dd"), rows[0].GetProperty("invoiceDate").GetString());
        Assert.Equal(900m, rows[0].GetProperty("grandTotal").GetDecimal());

        var missing = await _client.GetAsync($"/api/v1/patients/{Guid.NewGuid()}/billings");
        Assert.Equal(System.Net.HttpStatusCode.NotFound, missing.StatusCode);
    }
}