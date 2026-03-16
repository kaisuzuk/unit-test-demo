using UnitTestDemo.Api.Domain;
using UnitTestDemo.Api.Services;
using Xunit;

namespace UnitTestDemo.Api.Tests.Services;

public sealed class OrderPricingCalculatorTests
{
    [Fact]
    public void Calculate_MultipleLines_ReturnsLineTotalsAndGrandTotal()
    {
        // 複数明細の価格計算で、各明細金額と合計金額が正しく算出されることを検証する。
        // Arrange
        var calculator = new OrderPricingCalculator();
        var notebook = CreateProduct("PRD-100", 120m);
        var pen = CreateProduct("PRD-200", 80m);

        // Act
        var result = calculator.Calculate(new[]
        {
            new OrderPricingItem(notebook, 2),
            new OrderPricingItem(pen, 3)
        });

        // Assert
        Assert.Equal(2, result.Lines.Count);
        Assert.Equal(240m, result.Lines[0].LineTotal);
        Assert.Equal(240m, result.Lines[1].LineTotal);
        Assert.Equal(480m, result.TotalAmount);
    }

    [Fact]
    public void Calculate_UsesProductUnitPriceForEachLine()
    {
        // 明細計算で商品マスタの単価がそのまま使われることを検証する。
        // Arrange
        var calculator = new OrderPricingCalculator();
        var product = CreateProduct("PRD-300", 99.5m);

        // Act
        var result = calculator.Calculate(new[]
        {
            new OrderPricingItem(product, 4)
        });

        // Assert
        Assert.Single(result.Lines);
        Assert.Equal(99.5m, result.Lines[0].UnitPrice);
        Assert.Equal(398.0m, result.Lines[0].LineTotal);
        Assert.Equal(398.0m, result.TotalAmount);
    }

    private static Product CreateProduct(string productCode, decimal unitPrice)
    {
        return new Product
        {
            Id = Guid.NewGuid(),
            AccountId = Guid.NewGuid(),
            SupplierId = Guid.NewGuid(),
            ProductCode = productCode,
            ProductName = productCode,
            UnitPrice = unitPrice,
            IsActive = true,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }
}
