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

public sealed class ProvincialCreditRetryTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ProvincialCreditRetryTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Retry_credit_pra_after_failure_enqueues_provincial_credit_outbox()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "PRA Credit Retry", "3520212345704", null, "Punjab", "Lahore", null));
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
            new { reason = "Reversal after failed PRA credit test setup" });
        creditRes.EnsureSuccessStatusCode();
        var creditId = (await creditRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var submissions = scope.ServiceProvider.GetRequiredService<IProvincialSubmissionRepository>();
            await submissions.AddAsync(
                InMemorySeed.DemoTenantId,
                creditId,
                "PRA-CREDIT",
                "{}",
                null,
                success: false,
                referenceNo: null,
                error: "pra_credit_test_failure",
                CancellationToken.None);
        }

        var retryRes = await _client.PostAsync($"/api/v1/billings/{billingId}/credit-note/retry-pra", null);
        retryRes.EnsureSuccessStatusCode();

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var outbox = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
            var creditIdJson = creditId.ToString();
            var batch = await outbox.ClaimPendingAsync(50, CancellationToken.None);
            Assert.Contains(
                batch,
                m => m.MessageType == "ProvincialCreditPost" && m.Payload.Contains(creditIdJson, StringComparison.Ordinal));
        }
    }
}