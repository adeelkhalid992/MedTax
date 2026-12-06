using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class BillingLedgerFilterTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public BillingLedgerFilterTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Billing_ledger_search_by_patient_name_returns_matching_invoice_only()
    {
        var patientA = await RegisterPatientAsync("Zephyr Ledger Alpha", "3520212345601");
        var patientB = await RegisterPatientAsync("Zephyr Ledger Beta", "3520212345602");
        var invoiceA = await CreateBillingAsync(patientA);
        await CreateBillingAsync(patientB);

        var res = await _client.GetAsync("/api/v1/reports/billing-ledger?search=Zephyr%20Ledger%20Alpha");
        res.EnsureSuccessStatusCode();
        var rows = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, rows.ValueKind);
        Assert.Equal(1, rows.GetArrayLength());
        Assert.Equal(invoiceA, rows[0].GetProperty("invoiceNumber").GetString());
    }

    [Fact]
    public async Task Billing_ledger_patientId_filter_limits_rows()
    {
        var patientA = await RegisterPatientAsync("Ledger Gamma Unique", "3520212345603");
        var patientB = await RegisterPatientAsync("Ledger Delta Unique", "3520212345604");
        await CreateBillingAsync(patientA);
        await CreateBillingAsync(patientB);

        var res = await _client.GetAsync($"/api/v1/reports/billing-ledger?patientId={patientA}");
        res.EnsureSuccessStatusCode();
        var rows = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, rows.GetArrayLength());
        Assert.Equal(patientA.ToString(), rows[0].GetProperty("patientId").GetString());
    }

    [Fact]
    public async Task Billing_ledger_export_respects_patientId_query()
    {
        var patientA = await RegisterPatientAsync("Ledger Export Unique", "3520212345605");
        var patientB = await RegisterPatientAsync("Ledger Other Unique", "3520212345606");
        var invoiceA = await CreateBillingAsync(patientA);
        await CreateBillingAsync(patientB);

        var exportRes = await _client.GetAsync($"/api/v1/reports/billing-ledger/export?patientId={patientA}");
        exportRes.EnsureSuccessStatusCode();
        var csv = await exportRes.Content.ReadAsStringAsync();
        Assert.Contains(invoiceA, csv, StringComparison.Ordinal);
        Assert.Contains("Ledger Export Unique", csv, StringComparison.Ordinal);
        Assert.DoesNotContain("Ledger Other Unique", csv, StringComparison.Ordinal);
    }

    private async Task<Guid> RegisterPatientAsync(string name, string cnic)
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            name,
            cnic,
            null,
            "Punjab",
            "Lahore",
            null));
        patientRes.EnsureSuccessStatusCode();
        return (await patientRes.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();
    }

    private async Task<string> CreateBillingAsync(Guid patientId)
    {
        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            DateOnly.FromDateTime(DateTime.UtcNow),
            [new CreateBillingLineDto("Consultation", 1, 2000m, "998314")],
            SubmitToFbr: false));
        billingRes.EnsureSuccessStatusCode();
        return (await billingRes.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("invoiceNumber").GetString()!;
    }
}