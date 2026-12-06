using FluentValidation;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;
using MedTax.SharedKernel.Abstractions;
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
    IValidator<RegisterPatientCommand> validator)
{
    public async Task<Patient> HandleAsync(RegisterPatientCommand command, CancellationToken ct)
    {
        if (tenantContext.TenantId is not Guid tenantId)
            throw new InvalidOperationException("tenant_required");

        await validator.ValidateAndThrowAsync(command, ct);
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
            Province = command.Province.Trim(),
            District = command.District.Trim(),
            Address = command.Address?.Trim(),
            CreatedAtUtc = DateTime.UtcNow,
        };
        return await patients.CreateAsync(patient, ct);
    }
}