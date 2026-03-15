namespace UnitTestDemo.Api.Domain;

public sealed class Product
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public string ProductCode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public Guid SupplierId { get; set; }

    public decimal UnitPrice { get; set; }

    public bool IsActive { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public Supplier? Supplier { get; set; }
}
