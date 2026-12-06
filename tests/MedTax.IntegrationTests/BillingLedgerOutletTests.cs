using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class BillingLedgerOutletTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public BillingLedgerOutletTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Billing_ledger_includes_outlet_name()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Outlet Ledger Patient", "3520212345700", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoEmergencyOutletId,
            DateOnly.FromDateTime(DateTime.UtcNow),
            [new CreateBillingLineDto("Consultation", 1, 800m, "998314")],
            SubmitToFbr: false));
        billingRes.EnsureSuccessStatusCode();
        var invoiceNumber = (await billingRes.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("invoiceNumber").GetString();

        var ledgerRes = await _client.GetAsync("/api/v1/reports/billing-ledger");
        ledgerRes.EnsureSuccessStatusCode();
        var rows = await ledgerRes.Content.ReadFromJsonAsync<JsonElement>();
        var row = rows.EnumerateArray()
            .First(e => e.GetProperty("invoiceNumber").GetString() == invoiceNumber);
        Assert.Equal("Emergency", row.GetProperty("outletName").GetString());
    }
}