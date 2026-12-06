namespace MedTax.Application.Abstractions.Persistence;

public interface IOutboxRepository
{
    Task EnqueueAsync(Guid tenantId, string messageType, string payload, CancellationToken ct);
    Task<IReadOnlyList<OutboxMessage>> ClaimPendingAsync(int batchSize, CancellationToken ct);
    Task MarkCompletedAsync(Guid id, CancellationToken ct);
    Task MarkFailedAsync(Guid id, string error, CancellationToken ct);

    Task<int> CountPendingAsync(Guid tenantId, CancellationToken ct);
}

public sealed record OutboxMessage(Guid Id, Guid TenantId, string MessageType, string Payload, int Attempts);