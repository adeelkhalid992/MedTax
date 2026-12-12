using MedTax.Application.Abstractions.Reference;

namespace MedTax.Application.Reference;

public sealed class GeoReferenceService : IGeoReferenceService
{
    private GeoReferenceSnapshot? _snapshot;

    public void SetSnapshot(GeoReferenceSnapshot snapshot) => _snapshot = snapshot;

    private GeoReferenceSnapshot Snapshot =>
        _snapshot ?? throw new InvalidOperationException("Geo reference has not been loaded from the database.");

    public IReadOnlyList<string> ListProvinces() => Snapshot.ListProvinces();

    public IReadOnlyList<string> ListDistricts(string province) => Snapshot.ListDistricts(province);

    public bool TryGetCanonicalProvince(string? province, out string canonical) =>
        Snapshot.TryGetCanonicalProvince(province, out canonical);

    public bool TryGetCanonicalDistrict(
        string province,
        string? district,
        out string canonicalProvince,
        out string canonicalDistrict) =>
        Snapshot.TryGetCanonicalDistrict(province, district, out canonicalProvince, out canonicalDistrict);

    public bool IsValidPair(string province, string district) => Snapshot.IsValidPair(province, district);
}