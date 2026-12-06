using FluentValidation;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using MedTax.SharedKernel.Abstractions;
using Pakistan.Fiscal.Core.Validation;

namespace MedTax.Application.Catalog;

public sealed record UpsertCatalogServiceCommand(
    Guid? Id,
    string Name,
    decimal DefaultRate,
    string HsCode,
    byte LineType,
    int SortOrder,
    bool IsActive = true);

public sealed class UpsertCatalogServiceCommandValidator : AbstractValidator<UpsertCatalogServiceCommand>
{
    public UpsertCatalogServiceCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(FieldLimits.PatientNameMax);
        RuleFor(x => x.HsCode).NotEmpty().MaximumLength(10);
        RuleFor(x => x.DefaultRate).GreaterThanOrEqualTo(0).LessThanOrEqualTo(FieldLimits.MaxFee);
        RuleFor(x => x.LineType).InclusiveBetween((byte)1, (byte)2);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpsertCatalogServiceHandler(
    ITenantContext tenantContext,
    ICatalogRepository catalog,
    IValidator<UpsertCatalogServiceCommand> validator)
{
    public async Task<CatalogService> HandleAsync(UpsertCatalogServiceCommand command, CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        await validator.ValidateAndThrowAsync(command, ct);

        if (command.Id is null || command.Id == Guid.Empty)
        {
            var created = new CatalogService
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = command.Name.Trim(),
                DefaultRate = command.DefaultRate,
                HsCode = command.HsCode.Trim(),
                LineType = command.LineType,
                SortOrder = command.SortOrder,
                IsActive = command.IsActive,
            };
            return await catalog.CreateAsync(created, ct);
        }

        var existing = await catalog.GetByIdAsync(tenantId, command.Id.Value, ct)
            ?? throw new InvalidOperationException("catalog_service_not_found");

        var updated = new CatalogService
        {
            Id = existing.Id,
            TenantId = tenantId,
            Name = command.Name.Trim(),
            DefaultRate = command.DefaultRate,
            HsCode = command.HsCode.Trim(),
            LineType = command.LineType,
            SortOrder = command.SortOrder,
            IsActive = command.IsActive,
        };
        await catalog.UpdateAsync(updated, ct);
        return updated;
    }
}