using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class BillingLedgerOutletFilterTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public BillingLedgerOutletFilterTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Billing_ledger_filters_by_outlet_id()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Outlet Filter Patient", "3520212345701", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var emergencyRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoEmergencyOutletId,
            today,
            [new CreateBillingLineDto("ER consult", 1, 900m, "998314")],
            SubmitToFbr: false));
        emergencyRes.EnsureSuccessStatusCode();
        var emergencyId = (await emergencyRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var opdRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            today,
            [new CreateBillingLineDto("OPD consult", 1, 700m, "998314")],
            SubmitToFbr: false));
        opdRes.EnsureSuccessStatusCode();
        var opdId = (await opdRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var emergencyOnly = await _client.GetAsync(
            $"/api/v1/reports/billing-ledger?outletId={InMemorySeed.DemoEmergencyOutletId}");
        emergencyOnly.EnsureSuccessStatusCode();
        var emergencyRows = await emergencyOnly.Content.ReadFromJsonAsync<JsonElement>();
        Assert.All(
            emergencyRows.EnumerateArray(),
            r => Assert.Equal("Emergency", r.GetProperty("outletName").GetString()));
        Assert.Contains(emergencyRows.EnumerateArray(), r => r.GetProperty("id").GetGuid() == emergencyId);
        Assert.DoesNotContain(emergencyRows.EnumerateArray(), r => r.GetProperty("id").GetGuid() == opdId);

        var opdOnly = await _client.GetAsync(
            $"/api/v1/reports/billing-ledger?outletId={InMemorySeed.DemoOutletId}");
        opdOnly.EnsureSuccessStatusCode();
        var opdRows = await opdOnly.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(opdRows.EnumerateArray(), r => r.GetProperty("id").GetGuid() == opdId);
        Assert.DoesNotContain(opdRows.EnumerateArray(), r => r.GetProperty("id").GetGuid() == emergencyId);

        var unknownOutlet = await _client.GetAsync(
            $"/api/v1/reports/billing-ledger?outletId={Guid.NewGuid()}");
        unknownOutlet.EnsureSuccessStatusCode();
        var empty = await unknownOutlet.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, empty.GetArrayLength());
    }
}