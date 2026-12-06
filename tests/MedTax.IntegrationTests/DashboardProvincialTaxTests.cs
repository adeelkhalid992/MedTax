using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class DashboardProvincialTaxTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public DashboardProvincialTaxTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Dashboard_includes_punjab_provincial_tax_totals()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "PRA Patient", "3520212345695", null, "Punjab", "Lahore", null));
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

        Assert.True(dashboard.GetProperty("provincialTaxToday").GetDecimal() >= 400m);
        Assert.True(dashboard.GetProperty("provincialTaxLast30Days").GetDecimal() >= 400m);
        Assert.True(dashboard.GetProperty("provincialTaxableInvoicesLast30Days").GetInt32() >= 1);
    }
}