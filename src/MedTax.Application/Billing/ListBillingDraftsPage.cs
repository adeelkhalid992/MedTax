using MedTax.Application.Abstractions.Persistence;
using MedTax.SharedKernel.Abstractions;

namespace MedTax.Application.Billing;

public sealed record BillingDraftPageRowDto(
    Guid Id,
    string InvoiceNumber,
    Guid PatientId,
    string PatientName,
    decimal GrandTotal,
    DateTime UpdatedAtUtc,
    string RowVersion);

public sealed record BillingDraftsPageDto(
    IReadOnlyList<BillingDraftPageRowDto> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed class ListBillingDraftsPageHandler(
    ITenantContext tenantContext,
    IOutletRepository outlets,
    IBillingRepository billings)
{
    public async Task<BillingDraftsPageDto> HandleAsync(
        Guid? outletId,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        if (outletId is Guid oid && await outlets.GetAsync(tenantId, oid, ct) is null)
            return new BillingDraftsPageDto([], 0, Math.Max(1, page), Math.Clamp(pageSize, 1, 50));

        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 50);
        var (items, total) = await billings.ListDraftsPageAsync(tenantId, outletId, safePage, safeSize, ct);
        var rows = items.Select(r => new BillingDraftPageRowDto(
            r.Id,
            r.InvoiceNumber,
            r.PatientId,
            r.PatientName,
            r.GrandTotal,
            r.UpdatedAtUtc,
            BillingRowVersion.ToBase64(r.RowVersion))).ToList();
        return new BillingDraftsPageDto(rows, total, safePage, safeSize);
    }
}