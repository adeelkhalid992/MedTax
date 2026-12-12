using Dapper;
using MedTax.Application.Abstractions.Reference;

namespace MedTax.Infrastructure.Persistence;

public sealed class SqlGeoReferenceRepository(ISqlConnectionFactory db) : IGeoReferenceRepository
{
    public async Task<GeoReferenceSnapshot> LoadAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = await db.OpenAsync(InMemorySeed.DemoTenantId, cancellationToken, bypassRls: true);

        var provinces = (await conn.QueryAsync<GeoProvinceRow>(
            """
            SELECT Id, Name, SortOrder
            FROM ref.Provinces
            ORDER BY SortOrder
            """)).ToList();

        if (provinces.Count == 0)
            throw new InvalidOperationException(
                "ref.Provinces is empty. Apply database migration 013_pakistan_geo_reference.sql.");

        var districts = (await conn.QueryAsync<GeoDistrictRow>(
            """
            SELECT p.Name AS ProvinceName, d.Name, d.SortOrder
            FROM ref.Districts d
            INNER JOIN ref.Provinces p ON p.Id = d.ProvinceId
            ORDER BY p.SortOrder, d.SortOrder
            """)).ToList();

        return GeoReferenceSnapshot.FromRows(provinces, districts);
    }
}