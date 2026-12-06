using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace MedTax.IntegrationTests;

public sealed class BillingLedgerCreditPraStatusTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public BillingLedgerCreditPraStatusTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Billing_ledger_includes_credit_note_pra_failed_when_submission_failed()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Ledger Credit PRA", "3520212345725", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            today,
            [new CreateBillingLineDto("Consultation", 1, 2500m, "998314")],
            SubmitToFbr: false,
            SubmitToProvincial: false));
        billingRes.EnsureSuccessStatusCode();
        var billingId = (await billingRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var detailRes = await _client.GetAsync($"/api/v1/billings/{billingId}");
        var lineId = (await detailRes.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("lines")[0].GetProperty("id").GetGuid();

        var creditRes = await _client.PostAsJsonAsync(
            $"/api/v1/billings/{billingId}/credit-note",
            new { reason = "Partial", lines = new[] { new { billingLineId = lineId, quantity = 1 } } });
        creditRes.EnsureSuccessStatusCode();
        var creditNoteId = (await creditRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        using (var scope = _factory.Services.CreateScope())
        {
            var submissions = scope.ServiceProvider.GetRequiredService<IProvincialSubmissionRepository>();
            await submissions.AddAsync(
                InMemorySeed.DemoTenantId,
                creditNoteId,
                "PRA-CREDIT",
                "{}",
                null,
                success: false,
                referenceNo: null,
                error: "pra_credit_ledger_test",
                CancellationToken.None);
        }

        var ledgerRes = await _client.GetAsync($"/api/v1/reports/billing-ledger?from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}");
        ledgerRes.EnsureSuccessStatusCode();
        var row = (await ledgerRes.Content.ReadFromJsonAsync<JsonElement>())
            .EnumerateArray()
            .First(e => e.GetProperty("id").GetGuid() == billingId);

        Assert.True(row.GetProperty("creditNotePraApplicable").GetBoolean());
        Assert.True(row.GetProperty("creditNotePraFailed").GetBoolean());
    }
}