namespace UnitTestDemo.Api.Domain;

public sealed class Order
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public Guid OrderedByUserId { get; set; }

    public Guid SupplierId { get; set; }

    public Guid WarehouseId { get; set; }

    public Guid OrderReasonId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public DateTime OrderedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public User? OrderedByUser { get; set; }

    public Supplier? Supplier { get; set; }

    public Warehouse? Warehouse { get; set; }

    public OrderReason? OrderReason { get; set; }

    public ICollection<OrderDetail> Details { get; set; } = new List<OrderDetail>();
}
