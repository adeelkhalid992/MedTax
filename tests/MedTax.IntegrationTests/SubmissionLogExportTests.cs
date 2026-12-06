using Microsoft.AspNetCore.Mvc.Testing;

namespace MedTax.IntegrationTests;

public sealed class SubmissionLogExportTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public SubmissionLogExportTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
        IntegrationAuth.AuthenticateAdminAsync(_client).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Fiscal_and_provincial_exports_return_csv()
    {
        var fiscalRes = await _client.GetAsync("/api/v1/reports/fiscal-log/export");
        fiscalRes.EnsureSuccessStatusCode();
        Assert.Equal("text/csv", fiscalRes.Content.Headers.ContentType?.MediaType);
        var fiscalCsv = await fiscalRes.Content.ReadAsStringAsync();
        Assert.StartsWith("SubmittedAtUtc,InvoiceNumber", fiscalCsv, StringComparison.Ordinal);

        var praRes = await _client.GetAsync("/api/v1/reports/provincial-log/export");
        praRes.EnsureSuccessStatusCode();
        var praCsv = await praRes.Content.ReadAsStringAsync();
        Assert.StartsWith("SubmittedAtUtc,InvoiceNumber,Rail", praCsv, StringComparison.Ordinal);
    }
}