using MedTax.Domain.Entities;

namespace MedTax.Infrastructure.Persistence;

internal static class CatalogSeed
{
    internal static IReadOnlyList<CatalogService> DemoServices() =>
    [
        new()
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333301"),
            TenantId = InMemorySeed.DemoTenantId,
            Name = "General consultation (OPD)",
            DefaultRate = 2000m,
            HsCode = "998314",
            LineType = 1,
            SortOrder = 10,
        },
        new()
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333302"),
            TenantId = InMemorySeed.DemoTenantId,
            Name = "Specialist consultation",
            DefaultRate = 3500m,
            HsCode = "998314",
            LineType = 1,
            SortOrder = 20,
        },
        new()
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333303"),
            TenantId = InMemorySeed.DemoTenantId,
            Name = "Laboratory panel",
            DefaultRate = 1500m,
            HsCode = "998314",
            LineType = 1,
            SortOrder = 30,
        },
        new()
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333304"),
            TenantId = InMemorySeed.DemoTenantId,
            Name = "Inpatient bed day",
            DefaultRate = 6000m,
            HsCode = "998314",
            LineType = 1,
            SortOrder = 40,
        },
    ];
}