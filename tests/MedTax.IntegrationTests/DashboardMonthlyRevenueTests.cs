using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class DashboardMonthlyRevenueTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public DashboardMonthlyRevenueTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Dashboard_includes_six_month_revenue_series()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Chart Patient", "3520212345694", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            today,
            [new CreateBillingLineDto("Consultation", 1, 2500m, "998314")],
            SubmitToFbr: false));
        billingRes.EnsureSuccessStatusCode();

        var dashboardRes = await _client.GetAsync("/api/v1/reports/dashboard");
        dashboardRes.EnsureSuccessStatusCode();
        var dashboard = await dashboardRes.Content.ReadFromJsonAsync<JsonElement>();
        var series = dashboard.GetProperty("monthlyRevenue");
        Assert.Equal(6, series.GetArrayLength());
        var currentMonth = $"{today.Year:0000}-{today.Month:00}";
        var current = series.EnumerateArray().First(e => e.GetProperty("month").GetString() == currentMonth);
        Assert.True(current.GetProperty("grandTotal").GetDecimal() >= 2500m);
    }
}