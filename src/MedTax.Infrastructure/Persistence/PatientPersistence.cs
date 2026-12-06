using MedTax.Application.Abstractions.Security;
using MedTax.Domain.Entities;

namespace MedTax.Infrastructure.Persistence;

internal static class PatientPersistence
{
    public static Patient MapToPatient(PatientRow row, ICnicProtector protector) =>
        new()
        {
            Id = row.Id,
            TenantId = row.TenantId,
            MrNumber = row.MrNumber,
            Name = row.Name,
            CnicDigits = protector.Unprotect(row.CnicEncrypted),
            Phone = row.Phone,
            Province = row.Province,
            District = row.District,
            Address = row.Address,
            CreatedAtUtc = row.CreatedAtUtc,
        };

    public sealed class PatientRow
    {
        public Guid Id { get; init; }
        public Guid TenantId { get; init; }
        public string MrNumber { get; init; } = "";
        public string Name { get; init; } = "";
        public byte[]? CnicEncrypted { get; init; }
        public string? Phone { get; init; }
        public string Province { get; init; } = "";
        public string District { get; init; } = "";
        public string? Address { get; init; }
        public DateTime CreatedAtUtc { get; init; }
    }
}