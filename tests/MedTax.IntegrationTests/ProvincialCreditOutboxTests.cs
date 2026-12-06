using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Billing;
using MedTax.Application.Fiscal;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace MedTax.IntegrationTests;

public sealed class ProvincialCreditOutboxTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ProvincialCreditOutboxTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Credit_note_with_punjab_tax_enqueues_and_posts_provincial_credit()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "PRA Credit Patient", "3520212345703", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            DateOnly.FromDateTime(DateTime.UtcNow),
            [new CreateBillingLineDto("Consultation", 1, 2500m, "998314")],
            SubmitToFbr: false,
            SubmitToProvincial: true));
        billingRes.EnsureSuccessStatusCode();
        var billingId = (await billingRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        Guid creditId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var outbox = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
            var provincial = scope.ServiceProvider.GetRequiredService<ProcessProvincialPostHandler>();
            var batch = await outbox.ClaimPendingAsync(50, CancellationToken.None);
            var saleMsg = batch.First(m => m.MessageType == "ProvincialPost");
            await provincial.HandleAsync(InMemorySeed.DemoTenantId, billingId, CancellationToken.None);
            await outbox.MarkCompletedAsync(saleMsg.Id, CancellationToken.None);
        }

        var creditRes = await _client.PostAsJsonAsync(
            $"/api/v1/billings/{billingId}/credit-note",
            new { reason = "Service cancelled same day" });
        creditRes.EnsureSuccessStatusCode();
        creditId = (await creditRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var outbox = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
            var provincialCredit = scope.ServiceProvider.GetRequiredService<ProcessProvincialCreditPostHandler>();
            var creditIdJson = creditId.ToString();
            var batch = await outbox.ClaimPendingAsync(50, CancellationToken.None);
            var msg = Assert.Single(
                batch,
                m => m.MessageType == "ProvincialCreditPost" && m.Payload.Contains(creditIdJson, StringComparison.Ordinal));
            await provincialCredit.HandleAsync(InMemorySeed.DemoTenantId, creditId, CancellationToken.None);
            await outbox.MarkCompletedAsync(msg.Id, CancellationToken.None);
        }

        var logRes = await _client.GetAsync("/api/v1/reports/provincial-log");
        logRes.EnsureSuccessStatusCode();
        var log = await logRes.Content.ReadFromJsonAsync<JsonElement>();
        var creditEntry = log.EnumerateArray()
            .FirstOrDefault(e => e.GetProperty("rail").GetString() == "PRA-CREDIT");
        Assert.True(creditEntry.ValueKind != JsonValueKind.Undefined);
        Assert.True(creditEntry.GetProperty("success").GetBoolean());
        Assert.StartsWith(
            "PRA-MOCK-CR",
            creditEntry.GetProperty("referenceNo").GetString(),
            StringComparison.Ordinal);
    }
}