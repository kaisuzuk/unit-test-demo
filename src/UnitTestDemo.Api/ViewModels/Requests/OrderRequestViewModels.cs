namespace UnitTestDemo.Api.ViewModels.Requests;

public sealed class CreateOrderRequestViewModel
{
    public Guid SupplierId { get; set; }

    public Guid WarehouseId { get; set; }

    public Guid ReasonId { get; set; }

    public string Notes { get; set; } = string.Empty;

    public List<CreateOrderLineRequestViewModel> Lines { get; set; } = new();
}

public sealed class CreateOrderLineRequestViewModel
{
    public Guid ProductId { get; set; }

    public int Quantity { get; set; }
}
