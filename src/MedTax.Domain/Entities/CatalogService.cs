namespace MedTax.Domain.Entities;

public sealed class CatalogService
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public string Name { get; init; } = "";
    public decimal DefaultRate { get; init; }
    public string HsCode { get; init; } = "998314";
    public byte LineType { get; init; } = 1;
    public int SortOrder { get; init; }
    public bool IsActive { get; init; } = true;
}