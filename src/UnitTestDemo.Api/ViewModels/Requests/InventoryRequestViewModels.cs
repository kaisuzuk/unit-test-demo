namespace UnitTestDemo.Api.ViewModels.Requests;

public sealed class CreateInventoryAdjustmentRequestViewModel
{
    public Guid ProductId { get; set; }

    public Guid WarehouseId { get; set; }

    public Guid ReasonId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitCost { get; set; }

    public string ReferenceNumber { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;
}
