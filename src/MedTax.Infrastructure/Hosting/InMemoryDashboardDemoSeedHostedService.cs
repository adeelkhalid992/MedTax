using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Common;
using MedTax.Domain.Entities;
using MedTax.Infrastructure.Persistence;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MedTax.Infrastructure.Hosting;

/// <summary>Seeds dashboard demo billings when running without SQL (in-memory persistence).</summary>
public sealed class InMemoryDashboardDemoSeedHostedService(
    InMemoryPatientRepository patients,
    InMemoryBillingRepository billings,
    InMemoryFiscalSubmissionRepository fiscal,
    InMemoryProvincialSubmissionRepository provincial,
    InMemoryOutboxRepository outbox,
    ILogger<InMemoryDashboardDemoSeedHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (await billings.GetByInvoiceNumberAsync(InMemorySeed.DemoTenantId, "INV-2044", cancellationToken) is not null)
        {
            return;
        }

        logger.LogInformation("Seeding in-memory dashboard demo data.");
        await DashboardDemoSeed.ApplyAsync(
            InMemorySeed.DemoTenantId,
            patients,
            billings,
            fiscal,
            provincial,
            outbox,
            cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}