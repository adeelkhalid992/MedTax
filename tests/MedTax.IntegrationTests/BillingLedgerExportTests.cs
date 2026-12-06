using System.Net.Http.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class BillingLedgerExportTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public BillingLedgerExportTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Billing_ledger_export_returns_csv_with_invoice_number()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Export Patient", "3520212345684", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>())
            .GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            DateOnly.FromDateTime(DateTime.UtcNow),
            [new CreateBillingLineDto("Consultation", 1, 2000m, "998314")],
            SubmitToFbr: false));
        billingRes.EnsureSuccessStatusCode();
        var invoiceNumber = (await billingRes.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>())
            .GetProperty("invoiceNumber").GetString();

        var exportRes = await _client.GetAsync("/api/v1/reports/billing-ledger/export");
        exportRes.EnsureSuccessStatusCode();
        Assert.Equal("text/csv", exportRes.Content.Headers.ContentType?.MediaType);

        var csv = await exportRes.Content.ReadAsStringAsync();
        Assert.Contains("OutletName", csv, StringComparison.Ordinal);
        Assert.Contains("PatientName", csv, StringComparison.Ordinal);
        Assert.Contains("InvoiceNumber", csv, StringComparison.Ordinal);
        Assert.Contains("Export Patient", csv, StringComparison.Ordinal);
        Assert.Contains(invoiceNumber!, csv, StringComparison.Ordinal);
    }
}