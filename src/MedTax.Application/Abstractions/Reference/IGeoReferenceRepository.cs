namespace MedTax.Application.Abstractions.Reference;

public interface IGeoReferenceRepository
{
    Task<GeoReferenceSnapshot> LoadAsync(CancellationToken cancellationToken = default);
}