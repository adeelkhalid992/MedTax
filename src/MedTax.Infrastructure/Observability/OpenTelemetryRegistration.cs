using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace MedTax.Infrastructure.Observability;

public static class OpenTelemetryRegistration
{
    public static IServiceCollection AddMedTaxOpenTelemetry(
        this IServiceCollection services,
        IConfiguration configuration,
        string serviceName)
    {
        var options = new OpenTelemetryOptions();
        configuration.GetSection(OpenTelemetryOptions.SectionName).Bind(options);
        if (string.IsNullOrWhiteSpace(options.OtlpEndpoint))
            return services;

        var endpoint = new Uri(options.OtlpEndpoint);
        var environmentName = string.IsNullOrWhiteSpace(options.Environment)
            ? "staging"
            : options.Environment;

        var builder = services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(serviceName, serviceVersion: "1.0.0")
                .AddAttributes([new KeyValuePair<string, object>("deployment.environment", environmentName)]));

        if (options.ExportLogs)
        {
            builder.WithLogging(
                logging => logging.AddOtlpExporter(otlp => otlp.Endpoint = endpoint),
                loggerOptions =>
                {
                    loggerOptions.IncludeFormattedMessage = true;
                    loggerOptions.IncludeScopes = true;
                });
        }

        builder.WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation(aspnet =>
                    {
                        aspnet.RecordException = true;
                        aspnet.Filter = ctx => ShouldTrace(ctx.Request.Path.Value);
                    })
                    .AddHttpClientInstrumentation()
                    .AddSqlClientInstrumentation();
                tracing.AddOtlpExporter(otlp => otlp.Endpoint = endpoint);
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddHttpClientInstrumentation();
                metrics.AddOtlpExporter(otlp => otlp.Endpoint = endpoint);
            });

        return services;
    }

    private static bool ShouldTrace(string? path) =>
        string.IsNullOrEmpty(path) || !path.StartsWith("/health", StringComparison.OrdinalIgnoreCase);
}