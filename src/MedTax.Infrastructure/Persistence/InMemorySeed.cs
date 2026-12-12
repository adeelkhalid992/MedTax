namespace MedTax.Infrastructure.Persistence;

public static class InMemorySeed
{
    public static readonly Guid DemoTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid DemoOutletId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid DemoEmergencyOutletId = Guid.Parse("22222222-2222-2222-2222-222222222333");

    public static readonly Guid OutletLahoreMain = Guid.Parse("22222222-2222-2222-2222-222222222401");
    public static readonly Guid OutletGulberg = Guid.Parse("22222222-2222-2222-2222-222222222402");
    public static readonly Guid OutletDha = Guid.Parse("22222222-2222-2222-2222-222222222403");
}