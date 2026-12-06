using MedTax.Domain.Entities;

namespace MedTax.Application.Abstractions.Persistence;

public interface ICreditNoteRepository
{
    Task<CreditNote?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct);

    Task<CreditNote?> GetByOriginalBillingIdAsync(Guid tenantId, Guid billingId, CancellationToken ct);

    Task<IReadOnlyList<CreditNote>> ListByOriginalBillingIdAsync(Guid tenantId, Guid billingId, CancellationToken ct);

    Task<CreditNote> CreateAsync(CreditNote creditNote, CancellationToken ct);

    Task UpdateFiscalAsync(Guid tenantId, Guid creditNoteId, FiscalStatus status, string? irn, CancellationToken ct);
}