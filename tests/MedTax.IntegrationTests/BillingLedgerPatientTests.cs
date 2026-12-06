using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class BillingLedgerPatientTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public BillingLedgerPatientTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Billing_ledger_includes_patient_name_and_mr_number()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Ledger Patient Z", "3520212345695", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patient = await patientRes.Content.ReadFromJsonAsync<JsonElement>();
        var patientId = patient.GetProperty("id").GetGuid();
        var mr = patient.GetProperty("mrNumber").GetString();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            DateOnly.FromDateTime(DateTime.UtcNow),
            [new CreateBillingLineDto("Consultation", 1, 1000m, "998314")],
            SubmitToFbr: false));
        billingRes.EnsureSuccessStatusCode();
        var invoiceNumber = (await billingRes.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("invoiceNumber").GetString();

        var ledgerRes = await _client.GetAsync("/api/v1/reports/billing-ledger");
        ledgerRes.EnsureSuccessStatusCode();
        var rows = await ledgerRes.Content.ReadFromJsonAsync<JsonElement>();
        var row = rows.EnumerateArray()
            .First(e => e.GetProperty("invoiceNumber").GetString() == invoiceNumber);
        Assert.Equal("Ledger Patient Z", row.GetProperty("patientName").GetString());
        Assert.Equal(mr, row.GetProperty("mrNumber").GetString());
    }
}