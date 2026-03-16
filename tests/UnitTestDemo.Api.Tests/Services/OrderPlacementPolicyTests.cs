using UnitTestDemo.Api;
using UnitTestDemo.Api.Domain;
using UnitTestDemo.Api.Services;
using Xunit;

namespace UnitTestDemo.Api.Tests.Services;

public sealed class OrderPlacementPolicyTests
{
    [Fact]
    public void EnsurePlaceable_InactiveWarehouse_ThrowsApiException()
    {
        // 非アクティブ倉庫への発注は業務ルール上拒否されることを検証する。
        // Arrange
        var policy = new OrderPlacementPolicy();
        var warehouse = CreateWarehouse(isActive: false);
        var supplier = CreateSupplier();
        var product = CreateProduct(supplier.Id, isActive: true);

        // Act
        var exception = Assert.Throws<ApiException>(() => policy.EnsurePlaceable(
            warehouse,
            supplier,
            new Dictionary<Guid, Product> { [product.Id] = product },
            new[] { new OrderPlacementLine(product.Id, 1) }));

        // Assert
        Assert.Equal("Cannot create orders against an inactive warehouse.", exception.Message);
    }

    [Fact]
    public void EnsurePlaceable_ProductSupplierMismatch_ThrowsApiException()
    {
        // 商品と仕入先の組み合わせが不整合な場合は発注不可となることを検証する。
        // Arrange
        var policy = new OrderPlacementPolicy();
        var warehouse = CreateWarehouse(isActive: true);
        var supplier = CreateSupplier("SUP-100");
        var anotherSupplierId = Guid.NewGuid();
        var product = CreateProduct(anotherSupplierId, isActive: true, productCode: "PRD-100");

        // Act
        var exception = Assert.Throws<ApiException>(() => policy.EnsurePlaceable(
            warehouse,
            supplier,
            new Dictionary<Guid, Product> { [product.Id] = product },
            new[] { new OrderPlacementLine(product.Id, 2) }));

        // Assert
        Assert.Equal($"Product {product.ProductCode} does not belong to supplier {supplier.SupplierCode}.", exception.Message);
    }

    [Fact]
    public void EnsurePlaceable_ValidLines_DoesNotThrow()
    {
        // 倉庫・商品・仕入先・数量がすべて妥当なら発注可能と判定されることを検証する。
        // Arrange
        var policy = new OrderPlacementPolicy();
        var warehouse = CreateWarehouse(isActive: true);
        var supplier = CreateSupplier("SUP-200");
        var product = CreateProduct(supplier.Id, isActive: true, productCode: "PRD-200");

        // Act
        var exception = Record.Exception(() => policy.EnsurePlaceable(
            warehouse,
            supplier,
            new Dictionary<Guid, Product> { [product.Id] = product },
            new[] { new OrderPlacementLine(product.Id, 5) }));

        // Assert
        Assert.Null(exception);
    }

    private static Warehouse CreateWarehouse(bool isActive)
    {
        return new Warehouse
        {
            Id = Guid.NewGuid(),
            AccountId = Guid.NewGuid(),
            WarehouseCode = "WHS-001",
            WarehouseName = "Main",
            Address = "Tokyo",
            IsActive = isActive,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    private static Supplier CreateSupplier(string supplierCode = "SUP-001")
    {
        return new Supplier
        {
            Id = Guid.NewGuid(),
            AccountId = Guid.NewGuid(),
            SupplierCode = supplierCode,
            SupplierName = supplierCode,
            ContactName = "Test",
            PhoneNumber = "000",
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    private static Product CreateProduct(Guid supplierId, bool isActive, string productCode = "PRD-001")
    {
        return new Product
        {
            Id = Guid.NewGuid(),
            AccountId = Guid.NewGuid(),
            SupplierId = supplierId,
            ProductCode = productCode,
            ProductName = productCode,
            UnitPrice = 100m,
            IsActive = isActive,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }
}
