using System.Text.Json;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Fiscal;

namespace MedTax.Workers;

public sealed class OutboxDispatcherWorker(
    IServiceProvider services,
    ILogger<OutboxDispatcherWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = services.CreateScope();
                var outbox = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
                var fiscal = scope.ServiceProvider.GetRequiredService<ProcessFiscalPostHandler>();
                var fiscalCredit = scope.ServiceProvider.GetRequiredService<ProcessFiscalCreditPostHandler>();
                var provincial = scope.ServiceProvider.GetRequiredService<ProcessProvincialPostHandler>();
                var provincialCredit = scope.ServiceProvider.GetRequiredService<ProcessProvincialCreditPostHandler>();
                var batch = await outbox.ClaimPendingAsync(10, stoppingToken);
                foreach (var msg in batch)
                {
                    try
                    {
                        if (msg.MessageType == "FiscalPost")
                        {
                            var doc = JsonDocument.Parse(msg.Payload);
                            var billingId = doc.RootElement.GetProperty("BillingId").GetGuid();
                            var tenantId = doc.RootElement.GetProperty("TenantId").GetGuid();
                            await fiscal.HandleAsync(tenantId, billingId, stoppingToken);
                        }
                        else if (msg.MessageType == "FiscalCreditPost")
                        {
                            var doc = JsonDocument.Parse(msg.Payload);
                            var creditNoteId = doc.RootElement.GetProperty("CreditNoteId").GetGuid();
                            var tenantId = doc.RootElement.GetProperty("TenantId").GetGuid();
                            await fiscalCredit.HandleAsync(tenantId, creditNoteId, stoppingToken);
                        }
                        else if (msg.MessageType == "ProvincialPost")
                        {
                            var doc = JsonDocument.Parse(msg.Payload);
                            var billingId = doc.RootElement.GetProperty("BillingId").GetGuid();
                            var tenantId = doc.RootElement.GetProperty("TenantId").GetGuid();
                            await provincial.HandleAsync(tenantId, billingId, stoppingToken);
                        }
                        else if (msg.MessageType == "ProvincialCreditPost")
                        {
                            var doc = JsonDocument.Parse(msg.Payload);
                            var creditNoteId = doc.RootElement.GetProperty("CreditNoteId").GetGuid();
                            var tenantId = doc.RootElement.GetProperty("TenantId").GetGuid();
                            await provincialCredit.HandleAsync(tenantId, creditNoteId, stoppingToken);
                        }

                        await outbox.MarkCompletedAsync(msg.Id, stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Outbox message {MessageId} ({MessageType}) failed", msg.Id, msg.MessageType);
                        await outbox.MarkFailedAsync(msg.Id, ex.Message, stoppingToken);
                    }
                }

                WorkerHealthSnapshot.RecordDispatch();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Outbox dispatch batch failed");
                WorkerHealthSnapshot.RecordDispatch();
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }
}