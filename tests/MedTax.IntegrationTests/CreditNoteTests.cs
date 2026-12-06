using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Domain.Entities;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace MedTax.IntegrationTests;

public sealed class CreditNoteTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public CreditNoteTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Create_credit_note_enqueues_fiscal_credit_when_original_posted()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Credit Patient", "3520212345697", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            null,
            [new CreateBillingLineDto("Consultation", 1, 2500m, "998314")],
            SubmitToFbr: false));
        billingRes.EnsureSuccessStatusCode();
        var billingId = (await billingRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        await using var scope = _factory.Services.CreateAsyncScope();
        var billings = scope.ServiceProvider.GetRequiredService<IBillingRepository>();
        await billings.UpdateFiscalAsync(InMemorySeed.DemoTenantId, billingId, FiscalStatus.Posted, "SAVED-IRN-001", CancellationToken.None);

        var creditRes = await _client.PostAsJsonAsync($"/api/v1/billings/{billingId}/credit-note", new { reason = "Wrong patient billed" });
        creditRes.EnsureSuccessStatusCode();
        var credit = await creditRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)FiscalStatus.Pending, credit.GetProperty("fiscalStatus").GetInt32());

        var detailRes = await _client.GetAsync($"/api/v1/billings/{billingId}");
        detailRes.EnsureSuccessStatusCode();
        var detail = await detailRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(detail.GetProperty("hasCreditNote").GetBoolean());

        var dup = await _client.PostAsJsonAsync($"/api/v1/billings/{billingId}/credit-note", new { reason = "Again" });
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
        var dupBody = await dup.Content.ReadAsStringAsync();
        Assert.Contains("credit_nothing_remaining", dupBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sequential_partial_credits_until_fully_credited()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Multi Credit Patient", "3520212345719", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            null,
            [new CreateBillingLineDto("Consultation", 2, 500m, "998314")],
            SubmitToFbr: false,
            SubmitToProvincial: false));
        billingRes.EnsureSuccessStatusCode();
        var billingId = (await billingRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var detailRes = await _client.GetAsync($"/api/v1/billings/{billingId}");
        detailRes.EnsureSuccessStatusCode();
        var detail = await detailRes.Content.ReadFromJsonAsync<JsonElement>();
        var lineId = detail.GetProperty("lines")[0].GetProperty("id").GetGuid();

        var first = await _client.PostAsJsonAsync(
            $"/api/v1/billings/{billingId}/credit-note",
            new { reason = "First unit", lines = new[] { new { billingLineId = lineId, quantity = 1 } } });
        first.EnsureSuccessStatusCode();
        Assert.Equal(500m, (await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("grandTotal").GetDecimal());

        var afterFirst = await (await _client.GetAsync($"/api/v1/billings/{billingId}")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(afterFirst.GetProperty("canIssueMoreCredit").GetBoolean());
        Assert.Equal(1, afterFirst.GetProperty("creditNoteCount").GetInt32());
        Assert.Equal(500m, afterFirst.GetProperty("totalCreditedGrandTotal").GetDecimal());
        Assert.Equal(1, afterFirst.GetProperty("lines")[0].GetProperty("creditRemainingQuantity").GetInt32());

        var second = await _client.PostAsJsonAsync(
            $"/api/v1/billings/{billingId}/credit-note",
            new { reason = "Second unit", lines = new[] { new { billingLineId = lineId, quantity = 1 } } });
        second.EnsureSuccessStatusCode();

        var afterSecond = await (await _client.GetAsync($"/api/v1/billings/{billingId}")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(afterSecond.GetProperty("canIssueMoreCredit").GetBoolean());
        Assert.Equal(2, afterSecond.GetProperty("creditNoteCount").GetInt32());
        Assert.Equal(1000m, afterSecond.GetProperty("totalCreditedGrandTotal").GetDecimal());

        var third = await _client.PostAsJsonAsync($"/api/v1/billings/{billingId}/credit-note", new { reason = "Too much" });
        Assert.Equal(HttpStatusCode.Conflict, third.StatusCode);
    }

    [Fact]
    public async Task Partial_credit_note_only_credits_selected_lines()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Partial Credit Patient", "3520212345702", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            null,
            [
                new CreateBillingLineDto("X-Ray", 1, 1200m, "998314"),
                new CreateBillingLineDto("Consultation", 1, 2500m, "998314"),
            ],
            SubmitToFbr: false));
        billingRes.EnsureSuccessStatusCode();
        var billingId = (await billingRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var detailRes = await _client.GetAsync($"/api/v1/billings/{billingId}");
        detailRes.EnsureSuccessStatusCode();
        var detail = await detailRes.Content.ReadFromJsonAsync<JsonElement>();
        var xrayLineId = detail.GetProperty("lines").EnumerateArray()
            .First(e => e.GetProperty("description").GetString() == "X-Ray")
            .GetProperty("id").GetGuid();

        var creditRes = await _client.PostAsJsonAsync(
            $"/api/v1/billings/{billingId}/credit-note",
            new
            {
                reason = "X-Ray not performed",
                lines = new[] { new { billingLineId = xrayLineId, quantity = 1 } },
            });
        creditRes.EnsureSuccessStatusCode();
        var credit = await creditRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1200m, credit.GetProperty("grandTotal").GetDecimal());
        Assert.Equal(1200m, credit.GetProperty("subtotal").GetDecimal());

        var afterCreditRes = await _client.GetAsync($"/api/v1/billings/{billingId}");
        afterCreditRes.EnsureSuccessStatusCode();
        var afterCredit = await afterCreditRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1200m, afterCredit.GetProperty("creditNoteGrandTotal").GetDecimal());
    }

    [Fact]
    public async Task Retry_credit_fbr_after_failure_sets_pending_and_enqueues_outbox()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Credit Retry Patient", "3520212345688", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            null,
            [new CreateBillingLineDto("Consultation", 1, 2500m, "998314")],
            SubmitToFbr: false));
        billingRes.EnsureSuccessStatusCode();
        var billingId = (await billingRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var billings = scope.ServiceProvider.GetRequiredService<IBillingRepository>();
            await billings.UpdateFiscalAsync(InMemorySeed.DemoTenantId, billingId, FiscalStatus.Posted, "SAVED-IRN-002", CancellationToken.None);
        }

        var creditRes = await _client.PostAsJsonAsync($"/api/v1/billings/{billingId}/credit-note", new { reason = "Duplicate charge" });
        creditRes.EnsureSuccessStatusCode();
        var creditId = (await creditRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var outbox = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
            var creditNotes = scope.ServiceProvider.GetRequiredService<ICreditNoteRepository>();
            var batch = await outbox.ClaimPendingAsync(50, CancellationToken.None);
            var creditIdJson = creditId.ToString();
            var msg = Assert.Single(
                batch,
                m => m.MessageType == "FiscalCreditPost" && m.Payload.Contains(creditIdJson, StringComparison.Ordinal));
            await outbox.MarkCompletedAsync(msg.Id, CancellationToken.None);
            await creditNotes.UpdateFiscalAsync(InMemorySeed.DemoTenantId, creditId, FiscalStatus.Failed, null, CancellationToken.None);
        }

        var retryRes = await _client.PostAsync($"/api/v1/billings/{billingId}/credit-note/retry-fbr", null);
        retryRes.EnsureSuccessStatusCode();

        var detailRes = await _client.GetAsync($"/api/v1/billings/{billingId}");
        var after = await detailRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)FiscalStatus.Pending, after.GetProperty("creditNoteFiscalStatus").GetInt32());

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var outbox = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
            var creditIdJson = creditId.ToString();
            var batch = await outbox.ClaimPendingAsync(50, CancellationToken.None);
            Assert.Contains(
                batch,
                m => m.MessageType == "FiscalCreditPost" && m.Payload.Contains(creditIdJson, StringComparison.Ordinal));
        }
    }
}