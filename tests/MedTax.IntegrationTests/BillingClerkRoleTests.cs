using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Patients;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class BillingClerkRoleTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public BillingClerkRoleTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Billing_clerk_can_bill_but_not_manage_users_or_fbr_settings()
    {
        var admin = _factory.CreateClient();
        await IntegrationAuth.AuthenticateAdminAsync(admin);

        var clerkName = $"bill{Guid.NewGuid():N}"[..11];
        var create = await admin.PostAsJsonAsync("/api/v1/users", new
        {
            username = clerkName,
            password = "MedTax!9",
            role = "BillingClerk",
            defaultOutletId = Guid.Empty,
        });
        create.EnsureSuccessStatusCode();

        var clerk = _factory.CreateClient();
        var login = await clerk.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = clerkName,
            password = "MedTax!9",
            tenantSlug = "demo-medical",
        });
        login.EnsureSuccessStatusCode();
        var loginJson = await login.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("BillingClerk", loginJson.GetProperty("role").GetString());
        var token = loginJson.GetProperty("accessToken").GetString()!;
        clerk.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var dashboard = await clerk.GetAsync("/api/v1/reports/dashboard");
        dashboard.EnsureSuccessStatusCode();

        var users = await clerk.GetAsync("/api/v1/users");
        Assert.Equal(HttpStatusCode.Forbidden, users.StatusCode);

        var fbrSettings = await clerk.GetAsync("/api/v1/settings/fbr");
        Assert.Equal(HttpStatusCode.Forbidden, fbrSettings.StatusCode);

        var patientRes = await clerk.PostAsJsonAsync("/api/v1/patients", new RegisterPatientCommand(
            "Clerk Patient", "3520212345696", null, "Punjab", "Lahore", null));
        patientRes.EnsureSuccessStatusCode();

        var catalog = await clerk.GetAsync("/api/v1/catalog/services?includeInactive=true");
        catalog.EnsureSuccessStatusCode();
        var catalogJson = await catalog.Content.ReadFromJsonAsync<JsonElement>();
        foreach (var row in catalogJson.EnumerateArray())
            Assert.True(row.GetProperty("isActive").GetBoolean());

        var mutateCatalog = await clerk.PostAsJsonAsync("/api/v1/catalog/services", new
        {
            name = "Blocked",
            defaultRate = 100m,
            hsCode = "998314",
            lineType = 1,
            sortOrder = 1,
        });
        Assert.Equal(HttpStatusCode.Forbidden, mutateCatalog.StatusCode);
    }
}