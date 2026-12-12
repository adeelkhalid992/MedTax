using MedTax.Domain.Entities;

namespace MedTax.Application.Abstractions.Persistence;

public interface IBillingRepository
{
    Task<BillingInvoice?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct);

    Task<BillingInvoice?> GetByInvoiceNumberAsync(Guid tenantId, string invoiceNumber, CancellationToken ct);
    Task<BillingInvoice> CreateAsync(BillingInvoice billing, CancellationToken ct);
    Task UpdateFiscalAsync(Guid tenantId, Guid billingId, FiscalStatus status, string? irn, CancellationToken ct);
    Task<IReadOnlyList<BillingInvoice>> ListLedgerAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        Guid? outletId,
        Guid? patientId,
        string? search,
        CancellationToken ct);

    Task<IReadOnlyList<BillingInvoice>> ListByPatientIdAsync(
        Guid tenantId,
        Guid patientId,
        int limit,
        CancellationToken ct);

    Task<IReadOnlyList<ServiceRevenueRow>> ListServiceRevenueAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        Guid? outletId,
        CancellationToken ct);
}

public sealed record ServiceRevenueRow(
    string ServiceName,
    int Quantity,
    int InvoiceCount,
    decimal Subtotal,
    decimal TaxAmount,
    decimal GrandTotal);

public interface IFiscalSubmissionRepository
{
    Task AddAsync(
        Guid tenantId,
        Guid billingId,
        string request,
        string? response,
        bool success,
        string? irn,
        string? error,
        string? invoiceNumberOverride,
        CancellationToken ct);
    Task<IReadOnlyList<FiscalSubmissionRow>> ListAsync(Guid tenantId, DateOnly? from, DateOnly? to, CancellationToken ct);

    Task<IReadOnlyDictionary<Guid, string>> GetLatestFailedErrorMessagesAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> billingIds,
        CancellationToken ct);
}

public sealed record FiscalSubmissionRow(
    Guid Id,
    Guid BillingId,
    string InvoiceNumber,
    DateTime SubmittedAtUtc,
    bool Success,
    string? Irn,
    string? ErrorMessage);