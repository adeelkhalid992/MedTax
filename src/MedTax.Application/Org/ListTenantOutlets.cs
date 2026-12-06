using MedTax.Application.Abstractions.Persistence;
using MedTax.SharedKernel.Abstractions;

namespace MedTax.Application.Org;

public sealed record TenantOutletDto(Guid Id, string Name);

public sealed class ListTenantOutletsHandler(IOutletRepository outlets, ITenantContext tenant)
{
    public async Task<IReadOnlyList<TenantOutletDto>> HandleAsync(CancellationToken ct)
    {
        if (tenant.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        var rows = await outlets.ListActiveAsync(tenantId, ct);
        return rows.Select(o => new TenantOutletDto(o.Id, o.Name)).ToList();
    }
}