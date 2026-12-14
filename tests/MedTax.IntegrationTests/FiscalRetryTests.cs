using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Fiscal;
using MedTax.Application.Patients;
using MedTax.Domain.Entities;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace MedTax.IntegrationTests;

public sealed class FiscalRetryTests : IClassFixture<MedTaxWebApplicationFactory>
{
    private readonly MedTaxWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public FiscalRetryTests(MedTaxWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Retry_fbr_after_failure_sets_pending_and_enqueues_outbox()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Retry Patient", "3520212345680", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            DateOnly.FromDateTime(DateTime.UtcNow),
            [new CreateBillingLineDto("Consultation", 1, 2500m, "998314")],
            SubmitToFbr: true));
        billingRes.EnsureSuccessStatusCode();
        var billingId = (await billingRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        using (var scope = _factory.Services.CreateScope())
        {
            var outbox = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
            var fiscal = scope.ServiceProvider.GetRequiredService<ProcessFiscalPostHandler>();
            var batch = await outbox.ClaimPendingAsync(50, CancellationToken.None);
            var msg = Assert.Single(
                batch,
                m => m.MessageType == "FiscalPost"
                    && m.Payload.Contains(billingId.ToString(), StringComparison.OrdinalIgnoreCase));
            await fiscal.HandleAsync(InMemorySeed.DemoTenantId, billingId, CancellationToken.None);
            await outbox.MarkCompletedAsync(msg.Id, CancellationToken.None);
        }

        var retryRes = await _client.PostAsync($"/api/v1/billings/{billingId}/retry-fbr", null);
        retryRes.EnsureSuccessStatusCode();

        var getRes = await _client.GetAsync($"/api/v1/billings/{billingId}");
        var after = await getRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)FiscalStatus.Pending, after.GetProperty("fiscalStatus").GetInt32());

        using (var scope = _factory.Services.CreateScope())
        {
            var outbox = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
            var batch = await outbox.ClaimPendingAsync(10, CancellationToken.None);
            Assert.Contains(batch, m => m.MessageType == "FiscalPost");
        }
    }
}