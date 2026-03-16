using UnitTestDemo.Api.Domain;

namespace UnitTestDemo.Api.Services;

public sealed class OrderPlacementPolicy
{
    public void EnsurePlaceable(
        Warehouse warehouse,
        Supplier supplier,
        IReadOnlyDictionary<Guid, Product> productsById,
        IReadOnlyList<OrderPlacementLine> lines)
    {
        if (!warehouse.IsActive)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Cannot create orders against an inactive warehouse.");
        }

        foreach (var line in lines)
        {
            if (line.Quantity <= 0)
            {
                throw new ApiException(StatusCodes.Status400BadRequest, "Order quantities must be greater than zero.");
            }

            if (!productsById.TryGetValue(line.ProductId, out var product))
            {
                throw new ApiException(StatusCodes.Status400BadRequest, "One or more products were not found.");
            }

            if (!product.IsActive)
            {
                throw new ApiException(StatusCodes.Status400BadRequest, $"Product {product.ProductCode} is inactive.");
            }

            if (product.SupplierId != supplier.Id)
            {
                throw new ApiException(
                    StatusCodes.Status400BadRequest,
                    $"Product {product.ProductCode} does not belong to supplier {supplier.SupplierCode}.");
            }
        }
    }
}

public sealed record OrderPlacementLine(Guid ProductId, int Quantity);
