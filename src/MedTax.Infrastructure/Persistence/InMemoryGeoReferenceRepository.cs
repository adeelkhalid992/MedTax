using MedTax.Application.Abstractions.Reference;
using Pakistan.Fiscal.Core.Reference;

namespace MedTax.Infrastructure.Persistence;

/// <summary>
/// Local dev without SQL: mirrors migration 013 via embedded seed (not used when SQL + ref tables are configured).
/// </summary>
public sealed class InMemoryGeoReferenceRepository : IGeoReferenceRepository
{
    public Task<GeoReferenceSnapshot> LoadAsync(CancellationToken cancellationToken = default)
    {
        var provinces = PakistanGeo.ListProvinces()
            .Select((name, index) => new GeoProvinceRow((byte)(index + 1), name, (short)(index + 1)))
            .ToList();

        var districts = new List<GeoDistrictRow>();
        foreach (var province in PakistanGeo.ListProvinces())
        {
            var sort = 0;
            foreach (var district in PakistanGeo.ListDistricts(province))
                districts.Add(new GeoDistrictRow(province, district, (short)++sort));
        }

        return Task.FromResult(GeoReferenceSnapshot.FromRows(provinces, districts));
    }
}