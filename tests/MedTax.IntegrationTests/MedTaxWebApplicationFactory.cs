using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace MedTax.IntegrationTests;

/// <summary>
/// CI and local default: in-memory persistence (empty connection string, no SQL migrations on startup).
/// </summary>
public class MedTaxWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", "");
        builder.UseSetting("Database:Migrations:ApplyOnStartup", "false");
        builder.UseSetting("Database:Migrations:IncludeOptionalSeeds", "false");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = "",
                ["Database:Migrations:ApplyOnStartup"] = "false",
                ["Database:Migrations:IncludeOptionalSeeds"] = "false",
            });
        });
    }
}

/// <summary>
/// Real SQL Server (Docker / MedTax_TEST_SQL). Use only with <c>Category=SqlServer</c> tests.
/// </summary>
public sealed class MedTaxSqlWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var sql = SqlServerFixture.ConnectionString;
        if (string.IsNullOrWhiteSpace(sql))
            throw new InvalidOperationException("MedTax_TEST_SQL or Docker SQL on 127.0.0.1,14335 is required for SqlServer tests.");

        builder.UseEnvironment(Environments.Development);
        builder.UseSetting("ConnectionStrings:Default", sql);
        builder.UseSetting("Database:Migrations:ApplyOnStartup", "true");
        builder.UseSetting("Database:Migrations:IncludeOptionalSeeds", "true");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = sql,
                ["Database:Migrations:ApplyOnStartup"] = "true",
                ["Database:Migrations:IncludeOptionalSeeds"] = "true",
            });
        });
    }
}