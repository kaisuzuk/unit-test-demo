namespace UnitTestDemo.Api.Domain;

public sealed class OrderDetail
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }

    public Guid ProductId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }

    public Order? Order { get; set; }

    public Product? Product { get; set; }
}
