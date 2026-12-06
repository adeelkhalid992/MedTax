namespace MedTax.Application.Abstractions.Persistence;

public interface IProvincialSubmissionRepository
{
    Task AddAsync(
        Guid tenantId,
        Guid billingId,
        string rail,
        string request,
        string? response,
        bool success,
        string? referenceNo,
        string? error,
        CancellationToken ct);

    Task<IReadOnlyList<ProvincialSubmissionRow>> ListAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        CancellationToken ct);

    Task<ProvincialSubmissionRow?> GetLatestForBillingAsync(Guid tenantId, Guid billingId, CancellationToken ct);
}

public sealed record ProvincialSubmissionRow(
    Guid Id,
    Guid BillingId,
    Guid RetryBillingId,
    string InvoiceNumber,
    string Rail,
    DateTime SubmittedAtUtc,
    bool Success,
    string? ReferenceNo,
    string? ErrorMessage);