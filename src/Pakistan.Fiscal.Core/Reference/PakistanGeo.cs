using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pakistan.Fiscal.Core.Reference;

/// <summary>
/// Embedded province/district list for in-memory API dev only. Production data lives in
/// <c>ref.Provinces</c> / <c>ref.Districts</c> (migration <c>013_pakistan_geo_reference.sql</c>).
/// </summary>
public static class PakistanGeo
{
    private sealed record GeoFile(
        [property: JsonPropertyName("provinces")] GeoProvince[] Provinces);

    private sealed record GeoProvince(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("districts")] string[] Districts);

    private static readonly IReadOnlyList<string> ProvinceNames;
    private static readonly Dictionary<string, string> ProvinceCanonical;
    private static readonly Dictionary<string, Dictionary<string, string>> DistrictsByProvince;

    static PakistanGeo()
    {
        var json = ReadEmbeddedJson();
        var root = JsonSerializer.Deserialize<GeoFile>(json)
                   ?? throw new InvalidOperationException("pakistan-provinces-districts.json is invalid.");

        var provinceNames = new List<string>();
        ProvinceCanonical = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        DistrictsByProvince = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var p in root.Provinces)
        {
            if (string.IsNullOrWhiteSpace(p.Name) || p.Districts is null || p.Districts.Length == 0)
                throw new InvalidOperationException($"Invalid province entry: {p.Name}");

            provinceNames.Add(p.Name);
            ProvinceCanonical[p.Name] = p.Name;

            var districtMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in p.Districts)
            {
                if (string.IsNullOrWhiteSpace(d))
                    continue;
                districtMap[d] = d;
            }

            DistrictsByProvince[p.Name] = districtMap;
        }

        ProvinceNames = provinceNames;
    }

    public static IReadOnlyList<string> ListProvinces() => ProvinceNames;

    public static IReadOnlyList<string> ListDistricts(string province)
    {
        if (!TryGetCanonicalProvince(province, out var canonical))
            return Array.Empty<string>();

        return DistrictsByProvince[canonical].Values.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static bool TryGetCanonicalProvince(string? province, out string canonical)
    {
        canonical = "";
        if (string.IsNullOrWhiteSpace(province))
            return false;
        return ProvinceCanonical.TryGetValue(province.Trim(), out canonical!);
    }

    public static bool TryGetCanonicalDistrict(string province, string? district, out string canonicalProvince, out string canonicalDistrict)
    {
        canonicalProvince = "";
        canonicalDistrict = "";
        if (!TryGetCanonicalProvince(province, out canonicalProvince))
            return false;
        if (string.IsNullOrWhiteSpace(district))
            return false;
        return DistrictsByProvince[canonicalProvince].TryGetValue(district.Trim(), out canonicalDistrict!);
    }

    public static bool IsValidPair(string province, string district) =>
        TryGetCanonicalDistrict(province, district, out _, out _);

    private static string ReadEmbeddedJson()
    {
        var asm = typeof(PakistanGeo).Assembly;
        const string resourceName = "Pakistan.Fiscal.Core.Reference.pakistan-provinces-districts.json";
        using var stream = asm.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Missing embedded resource {resourceName}.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}