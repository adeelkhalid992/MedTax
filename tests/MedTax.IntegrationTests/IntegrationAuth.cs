using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace MedTax.IntegrationTests;

internal static class IntegrationAuth
{
    public static async Task AuthenticateAdminAsync(HttpClient client, CancellationToken ct = default)
    {
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { username = "admin", password = "admin" }, ct);
        login.EnsureSuccessStatusCode();
        var json = await login.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
        var token = json.GetProperty("accessToken").GetString()
            ?? throw new InvalidOperationException("login_missing_token");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}