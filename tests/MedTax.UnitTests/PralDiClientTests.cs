using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using Pakistan.Fiscal.Core.Contracts;
using Pakistan.Fiscal.Core.Pral;

namespace MedTax.UnitTests;

public sealed class PralDiClientTests
{
    [Fact]
    public async Task SubmitInvoiceAsync_parses_success()
    {
        const string body = """
            {"invoiceNumber":"IRN-1","validationResponse":{"statusCode":"00"}}
            """;
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        });
        var client = new PralDiClient(new FakeFactory(handler), Options.Create(new PralOptions()));
        var result = await client.SubmitInvoiceAsync(FiscalEnvironmentMode.Sandbox, "token", new { }, CancellationToken.None);
        Assert.True(result.Success);
        Assert.Equal("IRN-1", result.Irn);
    }

    private sealed class FakeFactory(HttpMessageHandler h) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(h, disposeHandler: false);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}