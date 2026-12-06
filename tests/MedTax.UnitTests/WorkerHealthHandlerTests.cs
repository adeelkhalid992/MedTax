using System.Net;
using System.Text;
using MedTax.Application.Ops;
using Microsoft.Extensions.Configuration;

namespace MedTax.UnitTests;

public sealed class WorkerHealthHandlerTests
{
    [Fact]
    public async Task Returns_parsed_health_when_worker_responds()
    {
        var handler = new WorkerHealthHandler(
            new StubHttpClientFactory(new HttpClient(new StubHandler(
                HttpStatusCode.OK,
                """{"status":"healthy","role":"outbox","lastDispatchUtc":"2026-12-05T08:00:00Z"}"""))),
            new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?> { ["Workers:HealthUrl"] = "http://worker/health" }).Build());

        var result = await handler.HandleAsync(CancellationToken.None);

        Assert.True(result.Reachable);
        Assert.Equal("healthy", result.Status);
        Assert.Equal("outbox", result.Role);
        Assert.NotNull(result.LastDispatchUtc);
    }

    [Fact]
    public async Task Returns_unreachable_when_url_not_configured()
    {
        var handler = new WorkerHealthHandler(
            new StubHttpClientFactory(new HttpClient(new StubHandler(HttpStatusCode.OK, "{}"))),
            new ConfigurationBuilder().Build());

        var result = await handler.HandleAsync(CancellationToken.None);

        Assert.False(result.Reachable);
        Assert.Equal("worker_health_url_not_configured", result.Reason);
    }

    private sealed class StubHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class StubHandler(HttpStatusCode code, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(code)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
    }
}