using MedTax.Domain.Entities;

namespace MedTax.Application.Abstractions.Persistence;

public interface IPatientRepository
{
    Task<Patient?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct);

    Task<IReadOnlyDictionary<Guid, Patient>> GetByIdsAsync(Guid tenantId, IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<IReadOnlyList<Patient>> SearchAsync(Guid tenantId, string? query, CancellationToken ct);

    Task<IReadOnlyList<Patient>> ListRecentAsync(Guid tenantId, int limit, CancellationToken ct);

    Task<Patient> CreateAsync(Patient patient, CancellationToken ct);
}