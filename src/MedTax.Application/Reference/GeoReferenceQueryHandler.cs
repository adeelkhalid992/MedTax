using MedTax.Application.Abstractions.Reference;

namespace MedTax.Application.Reference;

public sealed class GeoReferenceQueryHandler(IGeoReferenceService geo)
{
    public IReadOnlyList<ProvinceDto> ListProvinces() =>
        geo.ListProvinces().Select((name, index) => new ProvinceDto(index + 1, name)).ToList();

    public IReadOnlyList<DistrictDto>? ListDistricts(string province)
    {
        if (!geo.TryGetCanonicalProvince(province, out var canonical))
            return null;

        return geo.ListDistricts(canonical).Select((name, index) => new DistrictDto(index + 1, name)).ToList();
    }
}

public sealed record ProvinceDto(int SortOrder, string Name);

public sealed record DistrictDto(int SortOrder, string Name);