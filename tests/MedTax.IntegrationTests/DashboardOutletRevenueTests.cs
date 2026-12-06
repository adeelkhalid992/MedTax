using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class DashboardOutletRevenueTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public DashboardOutletRevenueTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Dashboard_breaks_down_revenue_by_outlet_last_30_days()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Dashboard Outlet Patient", "3520212345706", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoEmergencyOutletId,
            today,
            [new CreateBillingLineDto("ER visit", 1, 800m, "998314")],
            SubmitToFbr: false));

        await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            today,
            [new CreateBillingLineDto("OPD visit", 1, 950m, "998314")],
            SubmitToFbr: false));

        var dashboardRes = await _client.GetAsync("/api/v1/reports/dashboard");
        dashboardRes.EnsureSuccessStatusCode();
        var dashboard = await dashboardRes.Content.ReadFromJsonAsync<JsonElement>();
        var rows = dashboard.GetProperty("outletRevenueLast30Days").EnumerateArray().ToList();

        var emergency = rows.FirstOrDefault(r => r.GetProperty("outletName").GetString() == "Emergency");
        var opd = rows.FirstOrDefault(r => r.GetProperty("outletName").GetString() == "OPD");
        Assert.True(emergency.ValueKind != JsonValueKind.Undefined);
        Assert.True(opd.ValueKind != JsonValueKind.Undefined);
        Assert.Equal(800m, emergency.GetProperty("grandTotal").GetDecimal());
        Assert.Equal(950m, opd.GetProperty("grandTotal").GetDecimal());
    }
}