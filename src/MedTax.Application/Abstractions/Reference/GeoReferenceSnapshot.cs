namespace MedTax.Application.Abstractions.Reference;

public sealed class GeoReferenceSnapshot
{
    private readonly IReadOnlyList<string> _provinceNames;
    private readonly Dictionary<string, string> _provinceCanonical;
    private readonly Dictionary<string, Dictionary<string, string>> _districtsByProvince;

    private GeoReferenceSnapshot(
        IReadOnlyList<string> provinceNames,
        Dictionary<string, string> provinceCanonical,
        Dictionary<string, Dictionary<string, string>> districtsByProvince)
    {
        _provinceNames = provinceNames;
        _provinceCanonical = provinceCanonical;
        _districtsByProvince = districtsByProvince;
    }

    public static GeoReferenceSnapshot FromRows(
        IReadOnlyList<GeoProvinceRow> provinces,
        IReadOnlyList<GeoDistrictRow> districts)
    {
        var provinceNames = provinces.OrderBy(p => p.SortOrder).Select(p => p.Name).ToList();
        var provinceCanonical = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var districtsByProvince = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var p in provinces)
        {
            provinceCanonical[p.Name] = p.Name;
            districtsByProvince[p.Name] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        foreach (var d in districts)
        {
            if (!districtsByProvince.TryGetValue(d.ProvinceName, out var map))
                continue;
            map[d.Name] = d.Name;
        }

        return new GeoReferenceSnapshot(provinceNames, provinceCanonical, districtsByProvince);
    }

    public IReadOnlyList<string> ListProvinces() => _provinceNames;

    public IReadOnlyList<string> ListDistricts(string province)
    {
        if (!TryGetCanonicalProvince(province, out var canonical))
            return Array.Empty<string>();

        return _districtsByProvince[canonical].Values.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public bool TryGetCanonicalProvince(string? province, out string canonical)
    {
        canonical = "";
        if (string.IsNullOrWhiteSpace(province))
            return false;
        return _provinceCanonical.TryGetValue(province.Trim(), out canonical!);
    }

    public bool TryGetCanonicalDistrict(
        string province,
        string? district,
        out string canonicalProvince,
        out string canonicalDistrict)
    {
        canonicalProvince = "";
        canonicalDistrict = "";
        if (!TryGetCanonicalProvince(province, out canonicalProvince))
            return false;
        if (string.IsNullOrWhiteSpace(district))
            return false;
        return _districtsByProvince[canonicalProvince].TryGetValue(district.Trim(), out canonicalDistrict!);
    }

    public bool IsValidPair(string province, string district) =>
        TryGetCanonicalDistrict(province, district, out _, out _);
}

public sealed record GeoProvinceRow(byte Id, string Name, short SortOrder);

public sealed record GeoDistrictRow(string ProvinceName, string Name, short SortOrder);