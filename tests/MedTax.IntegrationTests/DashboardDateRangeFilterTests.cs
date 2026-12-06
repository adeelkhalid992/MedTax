using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class DashboardDateRangeFilterTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public DashboardDateRangeFilterTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Dashboard_period_excludes_invoices_outside_range()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var yesterday = today.AddDays(-1);

        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Dashboard Range Patient", "3520212345720", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            today,
            [new CreateBillingLineDto("Visit", 1, 600m, "998314")],
            SubmitToFbr: false,
            SubmitToProvincial: false));

        var inRangeRes = await _client.GetAsync(
            $"/api/v1/reports/dashboard?from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}");
        inRangeRes.EnsureSuccessStatusCode();
        var inRange = await inRangeRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(today.ToString("yyyy-MM-dd"), inRange.GetProperty("periodFrom").GetString());
        Assert.True(inRange.GetProperty("outletRevenueLast30Days").GetArrayLength() >= 1);

        var outOfRangeRes = await _client.GetAsync(
            $"/api/v1/reports/dashboard?from={yesterday:yyyy-MM-dd}&to={yesterday:yyyy-MM-dd}");
        outOfRangeRes.EnsureSuccessStatusCode();
        var outOfRange = await outOfRangeRes.Content.ReadFromJsonAsync<JsonElement>();
        var rows = outOfRange.GetProperty("outletRevenueLast30Days").EnumerateArray().ToList();
        Assert.DoesNotContain(rows, r => r.GetProperty("grandTotal").GetDecimal() == 600m);
    }

    [Fact]
    public async Task Dashboard_outlet_filter_limits_revenue_breakdown()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Dashboard Outlet Filter", "3520212345721", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoEmergencyOutletId,
            today,
            [new CreateBillingLineDto("ER", 1, 700m, "998314")],
            SubmitToFbr: false,
            SubmitToProvincial: false));

        await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            today,
            [new CreateBillingLineDto("OPD", 1, 900m, "998314")],
            SubmitToFbr: false,
            SubmitToProvincial: false));

        var erOnly = await _client.GetAsync(
            $"/api/v1/reports/dashboard?from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}&outletId={InMemorySeed.DemoEmergencyOutletId}");
        erOnly.EnsureSuccessStatusCode();
        var erDash = await erOnly.Content.ReadFromJsonAsync<JsonElement>();
        var erRows = erDash.GetProperty("outletRevenueLast30Days").EnumerateArray().ToList();
        Assert.Single(erRows);
        Assert.Equal(700m, erRows[0].GetProperty("grandTotal").GetDecimal());
    }

    [Fact]
    public async Task Dashboard_rejects_inverted_date_range()
    {
        var res = await _client.GetAsync("/api/v1/reports/dashboard?from=2026-12-10&to=2026-12-01");
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }
}