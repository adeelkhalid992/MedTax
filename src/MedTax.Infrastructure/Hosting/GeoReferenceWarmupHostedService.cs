using MedTax.Application.Abstractions.Reference;
using MedTax.Application.Reference;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MedTax.Infrastructure.Hosting;

/// <summary>Loads ref.Provinces / ref.Districts (or in-memory fallback) before the API serves traffic.</summary>
public sealed class GeoReferenceWarmupHostedService(
    IServiceProvider services,
    ILogger<GeoReferenceWarmupHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var repo = scope.ServiceProvider.GetRequiredService<IGeoReferenceRepository>();
        var geo = scope.ServiceProvider.GetRequiredService<GeoReferenceService>();

        var snapshot = await repo.LoadAsync(cancellationToken);
        geo.SetSnapshot(snapshot);
        logger.LogInformation("Geo reference loaded ({ProvinceCount} provinces)", snapshot.ListProvinces().Count);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}