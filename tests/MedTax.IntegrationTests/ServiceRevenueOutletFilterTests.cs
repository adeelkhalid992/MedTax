using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class ServiceRevenueOutletFilterTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ServiceRevenueOutletFilterTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Service_revenue_honors_outlet_filter()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Service Outlet Patient", "3520212345705", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoEmergencyOutletId,
            today,
            [new CreateBillingLineDto("ER triage", 1, 1100m, "998314")],
            SubmitToFbr: false));

        await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            today,
            [new CreateBillingLineDto("OPD consult", 1, 900m, "998314")],
            SubmitToFbr: false));

        var emergencyOnly = await _client.GetAsync(
            $"/api/v1/reports/service-revenue?from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}&outletId={InMemorySeed.DemoEmergencyOutletId}");
        emergencyOnly.EnsureSuccessStatusCode();
        var rows = await emergencyOnly.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, rows.GetArrayLength());
        Assert.Equal("ER triage", rows[0].GetProperty("serviceName").GetString());
        Assert.Equal(1100m, rows[0].GetProperty("subtotal").GetDecimal());

        var unknown = await _client.GetAsync(
            $"/api/v1/reports/service-revenue?outletId={Guid.NewGuid()}");
        unknown.EnsureSuccessStatusCode();
        var empty = await unknown.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, empty.GetArrayLength());
    }
}