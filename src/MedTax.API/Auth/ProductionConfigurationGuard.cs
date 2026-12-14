namespace MedTax.API.Auth;

internal static class ProductionConfigurationGuard
{
    internal const string DevJwtSigningKeyMarker = "Dev_Signing_Key";
    internal const string DevCnicKeyBase64 = "SG9zcGl0YWxGYnIuQ25pY0tleS5EZXZPbmx5ITMyYnk=";

    internal static void EnsureProductionReady(IHostEnvironment environment, IConfiguration configuration)
    {
        if (environment.IsDevelopment()
            || string.Equals(environment.EnvironmentName, "Docker", StringComparison.OrdinalIgnoreCase)
            || string.Equals(environment.EnvironmentName, "Testing", StringComparison.OrdinalIgnoreCase))
            return;

        var jwt = configuration.GetSection(JwtOptions.Section).Get<JwtOptions>();
        if (jwt is null
            || string.IsNullOrWhiteSpace(jwt.SigningKey)
            || jwt.SigningKey.Contains(DevJwtSigningKeyMarker, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Production requires Jwt:SigningKey (min 32 chars) via environment or appsettings.Production.json.");
        }

        var cnicKey = configuration["Security:CnicEncryption:KeyBase64"];
        if (string.IsNullOrWhiteSpace(cnicKey) || cnicKey == DevCnicKeyBase64)
        {
            throw new InvalidOperationException(
                "Production requires Security:CnicEncryption:KeyBase64 — generate a random 32-byte key, do not use the dev default.");
        }

        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
        if (origins is null || origins.Length == 0 || origins.All(string.IsNullOrWhiteSpace))
        {
            throw new InvalidOperationException("Production requires Cors:AllowedOrigins for your deployed web origin(s).");
        }
    }

    internal static bool IsDemoLogin(string username, string password) =>
        string.Equals(username, "admin", StringComparison.OrdinalIgnoreCase)
        && string.Equals(password, "admin", StringComparison.Ordinal);
}