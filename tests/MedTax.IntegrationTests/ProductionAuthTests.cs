using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace MedTax.IntegrationTests;

public sealed class ProductionAuthTests
{
    [Fact]
    public async Task Demo_login_is_disabled_in_production()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:SigningKey"] = "ProductionIntegrationTestSigningKey_Min32Chars!",
                    ["Security:CnicEncryption:KeyBase64"] = Convert.ToBase64String(
                        Encoding.UTF8.GetBytes("ProductionCnicKey32BytesMinLen!!")),
                    ["Cors:AllowedOrigins:0"] = "https://app.example.com",
                    ["ConnectionStrings:Default"] = "",
                });
            });
        });

        var client = factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/v1/auth/login", new { username = "admin", password = "admin" });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }
}