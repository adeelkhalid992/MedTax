namespace MedTax.SharedKernel.Abstractions;

public interface ITenantContext
{
    Guid? TenantId { get; }
    Guid? UserId { get; }
    Guid? OutletId { get; }
}

public sealed class TenantContext : ITenantContext
{
    public Guid? TenantId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? OutletId { get; set; }
}