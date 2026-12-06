using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class BillingLookupByInvoiceNumberTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public BillingLookupByInvoiceNumberTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Get_by_invoice_number_returns_billing_detail()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Lookup Patient", "3520212345726", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            DateOnly.FromDateTime(DateTime.UtcNow),
            [new CreateBillingLineDto("Visit", 1, 800m, "998314")],
            SubmitToFbr: false,
            SubmitToProvincial: false));
        billingRes.EnsureSuccessStatusCode();
        var created = await billingRes.Content.ReadFromJsonAsync<JsonElement>();
        var invoiceNumber = created.GetProperty("invoiceNumber").GetString()!;
        var billingId = created.GetProperty("id").GetGuid();

        var lookupRes = await _client.GetAsync($"/api/v1/billings/by-invoice/{Uri.EscapeDataString(invoiceNumber)}");
        lookupRes.EnsureSuccessStatusCode();
        var detail = await lookupRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(billingId, detail.GetProperty("id").GetGuid());
        Assert.Equal(invoiceNumber, detail.GetProperty("invoiceNumber").GetString());

        var missing = await _client.GetAsync("/api/v1/billings/by-invoice/INV-DOES-NOT-EXIST");
        Assert.Equal(System.Net.HttpStatusCode.NotFound, missing.StatusCode);
    }
}