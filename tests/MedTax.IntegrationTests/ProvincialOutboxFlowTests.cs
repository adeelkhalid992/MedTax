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

public sealed class ProvincialOutboxFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ProvincialOutboxFlowTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Punjab_tax_enqueues_provincial_post_and_mock_client_records_success()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "PRA Patient", "3520212345682", null, "Punjab", "Lahore", null));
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

        using var scope = _factory.Services.CreateScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
        var provincial = scope.ServiceProvider.GetRequiredService<ProcessProvincialPostHandler>();
        var batch = await outbox.ClaimPendingAsync(10, CancellationToken.None);
        var msg = Assert.Single(batch, m => m.MessageType == "ProvincialPost");
        var doc = JsonDocument.Parse(msg.Payload);
        Assert.Equal(billingId, doc.RootElement.GetProperty("BillingId").GetGuid());

        await provincial.HandleAsync(InMemorySeed.DemoTenantId, billingId, CancellationToken.None);
        await outbox.MarkCompletedAsync(msg.Id, CancellationToken.None);

        var logRes = await _client.GetAsync("/api/v1/reports/provincial-log");
        logRes.EnsureSuccessStatusCode();
        var log = await logRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(log.GetArrayLength() >= 1);
        Assert.True(log[0].GetProperty("success").GetBoolean());
        Assert.StartsWith("PRA-MOCK", log[0].GetProperty("referenceNo").GetString());
    }
}