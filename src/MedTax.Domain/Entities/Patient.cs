namespace MedTax.Domain.Entities;

public sealed class Patient
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public string MrNumber { get; init; } = "";
    public string Name { get; set; } = "";
    public string? CnicDigits { get; set; }
    public string? Phone { get; set; }
    public string Province { get; set; } = "";
    public string District { get; set; } = "";
    public string? Address { get; set; }
    public DateTime CreatedAtUtc { get; init; }
}