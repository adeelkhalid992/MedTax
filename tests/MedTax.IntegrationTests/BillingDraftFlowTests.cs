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

public sealed class BillingDraftFlowTests : IClassFixture<MedTaxWebApplicationFactory>
{
    private readonly MedTaxWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public BillingDraftFlowTests(MedTaxWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Save_update_finalize_draft_flow()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Draft Flow Patient", "3520299999999", "03009999999", "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var draftRes = await _client.PostAsJsonAsync("/api/v1/billings/drafts", new SaveBillingDraftCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            [new CreateBillingLineDto("Consultation", 1, 2500m, "998314")]));
        Assert.Equal(HttpStatusCode.Created, draftRes.StatusCode);
        var draftJson = await draftRes.Content.ReadFromJsonAsync<JsonElement>();
        var draftId = draftJson.GetProperty("id").GetGuid();
        Assert.Equal(0, draftJson.GetProperty("lifecycleStatus").GetInt32());
        Assert.StartsWith("DRAFT-", draftJson.GetProperty("invoiceNumber").GetString());

        var detailRes = await _client.GetAsync($"/api/v1/billings/{draftId}");
        detailRes.EnsureSuccessStatusCode();
        var detail = await detailRes.Content.ReadFromJsonAsync<JsonElement>();
        var rowVersion = detail.GetProperty("rowVersion").GetString()!;

        var updateRes = await _client.PutAsJsonAsync($"/api/v1/billings/{draftId}/draft", new
        {
            patientId,
            outletId = InMemorySeed.DemoOutletId,
            lines = new[] { new { description = "Consultation", quantity = 1, rate = 3000m, hsCode = "998314", lineType = (byte)1 } },
            rowVersion,
        });
        updateRes.EnsureSuccessStatusCode();

        var finalizeRes = await _client.PostAsJsonAsync($"/api/v1/billings/{draftId}/finalize", new
        {
            submitToFbr = true,
            submitToProvincial = false,
        });
        finalizeRes.EnsureSuccessStatusCode();
        var finalized = await finalizeRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, finalized.GetProperty("lifecycleStatus").GetInt32());
        Assert.StartsWith("INV-", finalized.GetProperty("invoiceNumber").GetString());
        Assert.Equal((int)FiscalStatus.Pending, finalized.GetProperty("fiscalStatus").GetInt32());

        using var scope = _factory.Services.CreateScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
        var batch = await outbox.ClaimPendingAsync(50, CancellationToken.None);
        Assert.Contains(batch, m => m.Payload.Contains(draftId.ToString(), StringComparison.OrdinalIgnoreCase));

        var ledgerRes = await _client.GetAsync("/api/v1/reports/billing-ledger");
        ledgerRes.EnsureSuccessStatusCode();
        var ledger = await ledgerRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.DoesNotContain(ledger.EnumerateArray(), e => e.GetProperty("id").GetGuid() == draftId && e.GetProperty("lifecycleStatus").GetInt32() == 0);

        var ledgerWithDraftsRes = await _client.GetAsync($"/api/v1/reports/billing-ledger/page?search=INV&includeDrafts=true");
        ledgerWithDraftsRes.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Credit_note_on_draft_returns_conflict()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Draft CN Patient", "3520288888888", "03008888888", "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var draftRes = await _client.PostAsJsonAsync("/api/v1/billings/drafts", new SaveBillingDraftCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            [new CreateBillingLineDto("Service", 1, 500m, "998314")]));
        var draftId = (await draftRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var cnRes = await _client.PostAsJsonAsync($"/api/v1/billings/{draftId}/credit-note", new { reason = "test" });
        Assert.Equal(HttpStatusCode.Conflict, cnRes.StatusCode);
    }

    [Fact]
    public async Task Delete_draft_removes_record()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Delete Draft Patient", "3520277777777", "03007777777", "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var draftRes = await _client.PostAsJsonAsync("/api/v1/billings/drafts", new SaveBillingDraftCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            [new CreateBillingLineDto("Service", 1, 500m, "998314")]));
        var draftId = (await draftRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var deleteRes = await _client.DeleteAsync($"/api/v1/billings/{draftId}/draft");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        var getRes = await _client.GetAsync($"/api/v1/billings/{draftId}");
        Assert.Equal(HttpStatusCode.NotFound, getRes.StatusCode);
    }
}