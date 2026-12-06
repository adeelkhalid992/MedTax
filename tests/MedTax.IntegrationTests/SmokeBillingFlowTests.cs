using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class SmokeBillingFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public SmokeBillingFlowTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Patient_then_billing_then_ledger_smoke()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Test Patient", "3520212345678", "03001234567", "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientJson = await patientRes.Content.ReadFromJsonAsync<JsonElement>();
        var patientId = patientJson.GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            DateOnly.FromDateTime(DateTime.UtcNow),
            [new CreateBillingLineDto("Consultation", 1, 2000m, "998314")],
            SubmitToFbr: false));
        billingRes.EnsureSuccessStatusCode();

        var ledgerRes = await _client.GetAsync("/api/v1/reports/billing-ledger");
        ledgerRes.EnsureSuccessStatusCode();

        var dashboardRes = await _client.GetAsync("/api/v1/reports/dashboard");
        dashboardRes.EnsureSuccessStatusCode();
        var dashboard = await dashboardRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(dashboard.GetProperty("todayInvoiceCount").GetInt32() >= 1);
        Assert.True(dashboard.GetProperty("outboxPendingCount").GetInt32() >= 0);
    }
}