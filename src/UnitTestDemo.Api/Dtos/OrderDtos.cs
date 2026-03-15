namespace UnitTestDemo.Api.Dtos;

public sealed class CreateOrderRequest
{
    public Guid SupplierId { get; set; }

    public Guid WarehouseId { get; set; }

    public Guid ReasonId { get; set; }

    public string Notes { get; set; } = string.Empty;

    public List<CreateOrderLineRequest> Lines { get; set; } = new();
}

public sealed class CreateOrderLineRequest
{
    public Guid ProductId { get; set; }

    public int Quantity { get; set; }
}

public sealed class OrderResponse
{
    public Guid OrderId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public Guid SupplierId { get; set; }

    public string SupplierName { get; set; } = string.Empty;

    public Guid WarehouseId { get; set; }

    public string WarehouseName { get; set; } = string.Empty;

    public Guid ReasonId { get; set; }

    public string ReasonName { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public DateTime OrderedAtUtc { get; set; }

    public List<OrderLineResponse> Lines { get; set; } = new();
}

public sealed class OrderLineResponse
{
    public Guid ProductId { get; set; }

    public string ProductCode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }
}
