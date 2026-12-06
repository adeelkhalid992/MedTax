using MedTax.Application.Abstractions.Persistence;
using MedTax.SharedKernel.Abstractions;
using Pakistan.Fiscal.Core.Validation;

namespace MedTax.Application.Org;

public sealed record TenantOutletAdminDto(Guid Id, string Name, bool IsActive);

public sealed record CreateOutletCommand(string Name);

public sealed record UpdateOutletCommand(Guid OutletId, string Name, bool IsActive);

public sealed class ListTenantOutletsAdminHandler(IOutletRepository outlets, ITenantContext tenant)
{
    public async Task<IReadOnlyList<TenantOutletAdminDto>> HandleAsync(bool includeInactive, CancellationToken ct)
    {
        if (tenant.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        var rows = await outlets.ListAsync(tenantId, includeInactive, ct);
        return rows.Select(o => new TenantOutletAdminDto(o.Id, o.Name, o.IsActive)).ToList();
    }
}

public sealed class CreateOutletHandler(IOutletRepository outlets, ITenantContext tenant)
{
    public async Task<TenantOutletAdminDto> HandleAsync(CreateOutletCommand command, CancellationToken ct)
    {
        if (tenant.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        OutletRules.ValidateName(command.Name);
        if (await outlets.FindByNameAsync(tenantId, command.Name.Trim(), ct) is not null)
            throw new InvalidOperationException("outlet_duplicate_name");

        var outlet = new TenantOutlet(Guid.NewGuid(), command.Name.Trim(), IsActive: true);
        await outlets.CreateAsync(tenantId, outlet, ct);
        return new TenantOutletAdminDto(outlet.Id, outlet.Name, outlet.IsActive);
    }
}

public sealed class UpdateOutletHandler(IOutletRepository outlets, ITenantContext tenant)
{
    public async Task<TenantOutletAdminDto> HandleAsync(UpdateOutletCommand command, CancellationToken ct)
    {
        if (tenant.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        OutletRules.ValidateName(command.Name);
        var existing = await outlets.GetByIdAsync(tenantId, command.OutletId, ct)
            ?? throw new InvalidOperationException("outlet_not_found");

        var duplicate = await outlets.FindByNameAsync(tenantId, command.Name.Trim(), ct);
        if (duplicate is not null && duplicate.Id != command.OutletId)
            throw new InvalidOperationException("outlet_duplicate_name");

        if (!command.IsActive)
        {
            var active = await outlets.ListActiveAsync(tenantId, ct);
            if (active.Count == 1 && active[0].Id == command.OutletId)
                throw new InvalidOperationException("cannot_deactivate_last_outlet");
        }

        var updated = existing with { Name = command.Name.Trim(), IsActive = command.IsActive };
        await outlets.UpdateAsync(tenantId, updated, ct);
        return new TenantOutletAdminDto(updated.Id, updated.Name, updated.IsActive);
    }
}

internal static class OutletRules
{
    internal static void ValidateName(string name)
    {
        var n = name.Trim();
        if (n.Length < FieldLimits.OutletNameMin || n.Length > FieldLimits.OutletNameMax)
            throw new InvalidOperationException("outlet_name_invalid");
    }
}