using UnitTestDemo.Api.Domain;

namespace UnitTestDemo.Api.Services;

public sealed class OrderPricingCalculator
{
    public OrderPricingResult Calculate(IReadOnlyList<OrderPricingItem> items)
    {
        var lines = new List<OrderPricingLine>(items.Count);
        decimal totalAmount = 0;

        foreach (var item in items)
        {
            var lineTotal = item.Product.UnitPrice * item.Quantity;
            totalAmount += lineTotal;

            lines.Add(new OrderPricingLine(
                item.Product,
                item.Quantity,
                item.Product.UnitPrice,
                lineTotal));
        }

        return new OrderPricingResult(lines, totalAmount);
    }
}

public sealed record OrderPricingItem(Product Product, int Quantity);

public sealed record OrderPricingLine(Product Product, int Quantity, decimal UnitPrice, decimal LineTotal);

public sealed record OrderPricingResult(IReadOnlyList<OrderPricingLine> Lines, decimal TotalAmount);
