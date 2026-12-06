using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace MedTax.Application.Ops;

public sealed record WorkerHealthResult(
    bool Reachable,
    string Status,
    string? Role,
    DateTime? LastDispatchUtc,
    string? Reason);

public sealed class WorkerHealthHandler(IHttpClientFactory httpClientFactory, IConfiguration configuration)
{
    public async Task<WorkerHealthResult> HandleAsync(CancellationToken ct)
    {
        var url = configuration["Workers:HealthUrl"];
        if (string.IsNullOrWhiteSpace(url))
        {
            return new WorkerHealthResult(
                false,
                "unknown",
                null,
                null,
                "worker_health_url_not_configured");
        }

        try
        {
            var client = httpClientFactory.CreateClient(nameof(WorkerHealthHandler));
            using var response = await client.GetAsync(url, ct);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
            var status = body.TryGetProperty("status", out var statusProp)
                ? statusProp.GetString() ?? "unknown"
                : "unknown";
            var role = body.TryGetProperty("role", out var roleProp) ? roleProp.GetString() : null;
            DateTime? lastDispatch = null;
            if (body.TryGetProperty("lastDispatchUtc", out var lastProp) &&
                lastProp.ValueKind == JsonValueKind.String &&
                DateTime.TryParse(lastProp.GetString(), out var parsed))
            {
                lastDispatch = DateTime.SpecifyKind(parsed, DateTimeKind.Utc);
            }

            var reason = body.TryGetProperty("reason", out var reasonProp) ? reasonProp.GetString() : null;
            if (!response.IsSuccessStatusCode && string.IsNullOrEmpty(reason))
                reason = $"http_{(int)response.StatusCode}";

            return new WorkerHealthResult(response.IsSuccessStatusCode, status, role, lastDispatch, reason);
        }
        catch (TaskCanceledException)
        {
            return new WorkerHealthResult(false, "unreachable", null, null, "worker_health_timeout");
        }
        catch (HttpRequestException)
        {
            return new WorkerHealthResult(false, "unreachable", null, null, "worker_health_connection_failed");
        }
    }
}