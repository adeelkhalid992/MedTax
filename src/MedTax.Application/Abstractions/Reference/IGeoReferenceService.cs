namespace MedTax.Application.Abstractions.Reference;

public interface IGeoReferenceService
{
    IReadOnlyList<string> ListProvinces();
    IReadOnlyList<string> ListDistricts(string province);
    bool TryGetCanonicalProvince(string? province, out string canonical);
    bool TryGetCanonicalDistrict(string province, string? district, out string canonicalProvince, out string canonicalDistrict);
    bool IsValidPair(string province, string district);
}