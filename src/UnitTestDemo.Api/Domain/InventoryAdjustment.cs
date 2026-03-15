namespace UnitTestDemo.Api.Domain;

public sealed class InventoryAdjustment
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public Guid AdjustedByUserId { get; set; }

    public Guid ProductId { get; set; }

    public Guid WarehouseId { get; set; }

    public Guid InventoryAdjustmentReasonId { get; set; }

    public int QuantityDelta { get; set; }

    public decimal UnitCost { get; set; }

    public string ReferenceNumber { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;

    public DateTime AdjustedAtUtc { get; set; }

    public User? AdjustedByUser { get; set; }

    public Product? Product { get; set; }

    public Warehouse? Warehouse { get; set; }

    public InventoryAdjustmentReason? InventoryAdjustmentReason { get; set; }
}
