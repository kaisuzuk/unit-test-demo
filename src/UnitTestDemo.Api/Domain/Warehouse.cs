namespace UnitTestDemo.Api.Domain;

public sealed class Warehouse
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public string WarehouseCode { get; set; } = string.Empty;

    public string WarehouseName { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
