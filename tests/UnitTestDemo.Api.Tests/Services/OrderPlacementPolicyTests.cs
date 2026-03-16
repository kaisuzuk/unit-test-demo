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
        var policy = new OrderPlacementPolicy();
        var warehouse = CreateWarehouse(isActive: false);
        var supplier = CreateSupplier();
        var product = CreateProduct(supplier.Id, isActive: true);

        var exception = Assert.Throws<ApiException>(() => policy.EnsurePlaceable(
            warehouse,
            supplier,
            new Dictionary<Guid, Product> { [product.Id] = product },
            new[] { new OrderPlacementLine(product.Id, 1) }));

        Assert.Equal("Cannot create orders against an inactive warehouse.", exception.Message);
    }

    [Fact]
    public void EnsurePlaceable_ProductSupplierMismatch_ThrowsApiException()
    {
        var policy = new OrderPlacementPolicy();
        var warehouse = CreateWarehouse(isActive: true);
        var supplier = CreateSupplier("SUP-100");
        var anotherSupplierId = Guid.NewGuid();
        var product = CreateProduct(anotherSupplierId, isActive: true, productCode: "PRD-100");

        var exception = Assert.Throws<ApiException>(() => policy.EnsurePlaceable(
            warehouse,
            supplier,
            new Dictionary<Guid, Product> { [product.Id] = product },
            new[] { new OrderPlacementLine(product.Id, 2) }));

        Assert.Equal($"Product {product.ProductCode} does not belong to supplier {supplier.SupplierCode}.", exception.Message);
    }

    [Fact]
    public void EnsurePlaceable_ValidLines_DoesNotThrow()
    {
        var policy = new OrderPlacementPolicy();
        var warehouse = CreateWarehouse(isActive: true);
        var supplier = CreateSupplier("SUP-200");
        var product = CreateProduct(supplier.Id, isActive: true, productCode: "PRD-200");

        var exception = Record.Exception(() => policy.EnsurePlaceable(
            warehouse,
            supplier,
            new Dictionary<Guid, Product> { [product.Id] = product },
            new[] { new OrderPlacementLine(product.Id, 5) }));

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
