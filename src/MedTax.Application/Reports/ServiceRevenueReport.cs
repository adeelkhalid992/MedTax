using MedTax.Application.Abstractions.Persistence;

namespace MedTax.Application.Reports;

public sealed class ServiceRevenueHandler(IBillingRepository billings, IOutletRepository outlets)
{
    public async Task<IReadOnlyList<ServiceRevenueRow>> HandleAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        Guid? outletId,
        CancellationToken ct)
    {
        if (outletId is Guid oid && await outlets.GetAsync(tenantId, oid, ct) is null)
            return [];

        return await billings.ListServiceRevenueAsync(tenantId, from, to, outletId, ct);
    }
}