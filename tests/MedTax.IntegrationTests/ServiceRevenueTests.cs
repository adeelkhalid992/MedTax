using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Billing;
using MedTax.Application.Patients;
using MedTax.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class ServiceRevenueTests : IClassFixture<MedTaxWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ServiceRevenueTests(MedTaxWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Service_revenue_aggregates_by_line_description()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var consultationSvc = $"Consultation-{Guid.NewGuid():N}";
        var labSvc = $"Lab CBC-{Guid.NewGuid():N}";
        var patientRes = await _client.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Revenue Patient", null, null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();
        var patientId = (await patientRes.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var billingRes = await _client.PostAsJsonAsync("/api/v1/billings", new CreateBillingCommand(
            patientId,
            InMemorySeed.DemoOutletId,
            today,
            [
                new CreateBillingLineDto(consultationSvc, 1, 2000m, "998314"),
                new CreateBillingLineDto(consultationSvc, 1, 1500m, "998314"),
                new CreateBillingLineDto(labSvc, 1, 800m, "998314"),
            ],
            SubmitToFbr: false));
        billingRes.EnsureSuccessStatusCode();

        var reportRes = await _client.GetAsync(
            $"/api/v1/reports/service-revenue?from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}");
        reportRes.EnsureSuccessStatusCode();
        var rows = await reportRes.Content.ReadFromJsonAsync<JsonElement>();

        var consultation = rows.EnumerateArray()
            .First(e => e.GetProperty("serviceName").GetString() == consultationSvc);
        Assert.Equal(2, consultation.GetProperty("quantity").GetInt32());
        Assert.Equal(3500m, consultation.GetProperty("subtotal").GetDecimal());

        var lab = rows.EnumerateArray().First(e => e.GetProperty("serviceName").GetString() == labSvc);
        Assert.Equal(800m, lab.GetProperty("subtotal").GetDecimal());
    }
}