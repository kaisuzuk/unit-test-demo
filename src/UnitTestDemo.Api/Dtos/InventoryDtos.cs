namespace UnitTestDemo.Api.Dtos;

public sealed class CreateInventoryAdjustmentRequest
{
    public Guid ProductId { get; set; }

    public Guid WarehouseId { get; set; }

    public Guid ReasonId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitCost { get; set; }

    public string ReferenceNumber { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;
}

public sealed class InventoryAdjustmentResponse
{
    public Guid InventoryAdjustmentId { get; set; }

    public Guid ProductId { get; set; }

    public string ProductCode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public Guid WarehouseId { get; set; }

    public string WarehouseName { get; set; } = string.Empty;

    public Guid ReasonId { get; set; }

    public string ReasonName { get; set; } = string.Empty;

    public string AdjustmentType { get; set; } = string.Empty;

    public int QuantityDelta { get; set; }

    public int BalanceAfterAdjustment { get; set; }

    public decimal UnitCost { get; set; }

    public string ReferenceNumber { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;

    public DateTime AdjustedAtUtc { get; set; }
}
