using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class ReportsDateFilterTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ReportsDateFilterTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Billing_ledger_honors_invoice_date_range()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Date Filter Patient", "3520212345685", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            today,
            [new CreateBillingLineDto("Consultation", 1, 2000m, "998314")],
            SubmitToFbr: false));
        billingRes.EnsureSuccessStatusCode();
        var invoiceNumber = (await billingRes.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("invoiceNumber").GetString();

        var inRange = await _client.GetAsync(
            $"/api/v1/reports/billing-ledger?from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}");
        inRange.EnsureSuccessStatusCode();
        var rows = await inRange.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(rows.GetArrayLength() >= 1);
        Assert.Contains(rows.EnumerateArray(), e => e.GetProperty("invoiceNumber").GetString() == invoiceNumber);

        var future = today.AddDays(10);
        var outOfRange = await _client.GetAsync(
            $"/api/v1/reports/billing-ledger?from={future:yyyy-MM-dd}&to={future:yyyy-MM-dd}");
        outOfRange.EnsureSuccessStatusCode();
        var empty = await outOfRange.Content.ReadFromJsonAsync<JsonElement>();
        Assert.DoesNotContain(empty.EnumerateArray(), e => e.GetProperty("invoiceNumber").GetString() == invoiceNumber);
    }
}