using FluentValidation;
using FluentValidation.Results;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using MedTax.SharedKernel.Abstractions;
using MedTax.Application.Abstractions.Reference;
using Pakistan.Fiscal.Core.Validation;

namespace MedTax.Application.Patients;

public sealed record RegisterPatientCommand(
    string Name,
    string? Cnic,
    string? Phone,
    string Province,
    string District,
    string? Address);

public sealed class RegisterPatientHandler(
    ITenantContext tenantContext,
    IPatientRepository patients,
    IGeoReferenceService geo,
    IValidator<RegisterPatientCommand> validator)
{
    public async Task<Patient> HandleAsync(RegisterPatientCommand command, CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        await validator.ValidateAndThrowAsync(command, ct);
        if (!geo.TryGetCanonicalDistrict(command.Province, command.District, out var province, out var district))
            throw new ValidationException([new ValidationFailure(nameof(command.District), "Invalid province or district.")]);
        var cnic = string.IsNullOrWhiteSpace(command.Cnic) ? null : FieldNormalizer.DigitsOnly(command.Cnic);
        var mr = $"MR-{DateTime.UtcNow:yyMMdd}-{Random.Shared.Next(1000, 9999)}";
        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            MrNumber = mr,
            Name = command.Name.Trim(),
            CnicDigits = cnic,
            Phone = command.Phone?.Trim(),
            Province = province,
            District = district,
            Address = command.Address?.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
        };
        return await patients.CreateAsync(patient, ct);
    }
}