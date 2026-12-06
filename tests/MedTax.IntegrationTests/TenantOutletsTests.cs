using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class TenantOutletsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public TenantOutletsTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task List_outlets_includes_opd_and_emergency()
    {
        var res = await _client.GetAsync("/api/v1/outlets");
        res.EnsureSuccessStatusCode();
        var outlets = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(outlets.GetArrayLength() >= 2);
        Assert.Contains(outlets.EnumerateArray(), o => o.GetProperty("name").GetString() == "OPD");
        Assert.Contains(outlets.EnumerateArray(), o => o.GetProperty("name").GetString() == "Emergency");
    }

    [Fact]
    public async Task Billing_rejects_unknown_outlet()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Outlet Test", "3520212345698", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            Guid.Parse("99999999-9999-9999-9999-999999999999"),
            null,
            [new CreateBillingLineDto("Consultation", 1, 600m, "998314")],
            SubmitToFbr: false));
        Assert.Equal(HttpStatusCode.NotFound, billingRes.StatusCode);
    }

    [Fact]
    public async Task Billing_accepts_emergency_outlet()
    {
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "ER Patient", "3520212345699", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoEmergencyOutletId,
            null,
            [new CreateBillingLineDto("Consultation", 1, 600m, "998314")],
            SubmitToFbr: false));
        billingRes.EnsureSuccessStatusCode();
    }
}