using Npgsql;
using UnitTestDemo.Api.Domain;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Repositories;
using UnitTestDemo.Api.ViewModels.Requests;

namespace UnitTestDemo.Api.Services;

public sealed class MasterDataService
{
    private readonly ProductRepository _productRepository;
    private readonly WarehouseRepository _warehouseRepository;
    private readonly SupplierRepository _supplierRepository;
    private readonly ReasonRepository _reasonRepository;

    public MasterDataService(
        ProductRepository productRepository,
        WarehouseRepository warehouseRepository,
        SupplierRepository supplierRepository,
        ReasonRepository reasonRepository)
    {
        _productRepository = productRepository;
        _warehouseRepository = warehouseRepository;
        _supplierRepository = supplierRepository;
        _reasonRepository = reasonRepository;
    }

    public async Task<List<ProductResponse>> GetProductsAsync(Guid accountId)
    {
        var products = await _productRepository.GetActiveByAccountAsync(accountId);
        return products.Select(product => new ProductResponse
        {
            ProductId = product.Id,
            ProductCode = product.ProductCode,
            ProductName = product.ProductName,
            SupplierId = product.SupplierId,
            SupplierName = product.Supplier?.SupplierName ?? string.Empty,
            UnitPrice = product.UnitPrice,
            IsActive = product.IsActive,
            UpdatedAtUtc = product.UpdatedAtUtc
        }).ToList();
    }

    public async Task<List<WarehouseResponse>> GetWarehousesAsync(Guid accountId)
    {
        var warehouses = await _warehouseRepository.GetByAccountAsync(accountId);
        return warehouses.Select(warehouse => new WarehouseResponse
        {
            WarehouseId = warehouse.Id,
            WarehouseCode = warehouse.WarehouseCode,
            WarehouseName = warehouse.WarehouseName,
            Address = warehouse.Address,
            IsActive = warehouse.IsActive,
            UpdatedAtUtc = warehouse.UpdatedAtUtc
        }).ToList();
    }

    public async Task<List<SupplierResponse>> GetSuppliersAsync(Guid accountId)
    {
        var suppliers = await _supplierRepository.GetByAccountAsync(accountId);
        return suppliers.Select(supplier => new SupplierResponse
        {
            SupplierId = supplier.Id,
            SupplierCode = supplier.SupplierCode,
            SupplierName = supplier.SupplierName,
            ContactName = supplier.ContactName,
            PhoneNumber = supplier.PhoneNumber,
            UpdatedAtUtc = supplier.UpdatedAtUtc
        }).ToList();
    }

    public async Task<List<ReasonResponse>> GetOrderReasonsAsync(Guid accountId)
    {
        var reasons = await _reasonRepository.GetOrderReasonsAsync(accountId);
        return reasons.Select(reason => new ReasonResponse
        {
            ReasonId = reason.Id,
            ReasonCode = reason.ReasonCode,
            ReasonName = reason.ReasonName,
            SortOrder = reason.SortOrder,
            UpdatedAtUtc = reason.UpdatedAtUtc
        }).ToList();
    }

    public async Task<List<ReasonResponse>> GetInventoryAdjustmentReasonsAsync(Guid accountId)
    {
        var reasons = await _reasonRepository.GetInventoryAdjustmentReasonsAsync(accountId);
        return reasons.Select(reason => new ReasonResponse
        {
            ReasonId = reason.Id,
            ReasonCode = reason.ReasonCode,
            ReasonName = reason.ReasonName,
            AdjustmentType = reason.AdjustmentType,
            SortOrder = reason.SortOrder,
            UpdatedAtUtc = reason.UpdatedAtUtc
        }).ToList();
    }

    public async Task<ProductResponse> CreateProductAsync(Guid accountId, UpsertProductRequestViewModel request)
    {
        ValidateProductRequest(request);
        await EnsureSupplierExistsAsync(accountId, request.SupplierId);

        var product = new Product
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            ProductCode = request.ProductCode.Trim(),
            ProductName = request.ProductName.Trim(),
            SupplierId = request.SupplierId,
            UnitPrice = request.UnitPrice,
            IsActive = request.IsActive,
            UpdatedAtUtc = DateTime.UtcNow
        };

        await ExecuteWithConstraintHandling(
            () => _productRepository.AddAsync(product),
            "Product code already exists.",
            "Product cannot be deleted or updated because it is referenced by business data.");

        return await GetProductResponseAsync(accountId, product.Id);
    }

    public async Task<ProductResponse> UpdateProductAsync(Guid accountId, Guid productId, UpsertProductRequestViewModel request)
    {
        ValidateProductRequest(request);
        var existing = await _productRepository.GetByIdAsync(accountId, productId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Product not found.");

        await EnsureSupplierExistsAsync(accountId, request.SupplierId);

        existing.ProductCode = request.ProductCode.Trim();
        existing.ProductName = request.ProductName.Trim();
        existing.SupplierId = request.SupplierId;
        existing.UnitPrice = request.UnitPrice;
        existing.IsActive = request.IsActive;
        existing.UpdatedAtUtc = DateTime.UtcNow;

        await ExecuteWithConstraintHandling(
            () => _productRepository.UpdateAsync(existing),
            "Product code already exists.",
            "Product cannot be updated because it is referenced by business data.");

        return await GetProductResponseAsync(accountId, productId);
    }

    public async Task DeleteProductAsync(Guid accountId, Guid productId)
    {
        var existing = await _productRepository.GetByIdAsync(accountId, productId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Product not found.");

        await ExecuteWithConstraintHandling(
            () => _productRepository.DeleteAsync(accountId, existing.Id),
            "Product code already exists.",
            "Product cannot be deleted because it is referenced by business data.");
    }

    public async Task<WarehouseResponse> CreateWarehouseAsync(Guid accountId, UpsertWarehouseRequestViewModel request)
    {
        ValidateWarehouseRequest(request);

        var warehouse = new Warehouse
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            WarehouseCode = request.WarehouseCode.Trim(),
            WarehouseName = request.WarehouseName.Trim(),
            Address = request.Address.Trim(),
            IsActive = request.IsActive,
            UpdatedAtUtc = DateTime.UtcNow
        };

        await ExecuteWithConstraintHandling(
            () => _warehouseRepository.AddAsync(warehouse),
            "Warehouse code already exists.",
            "Warehouse cannot be updated because it is referenced by business data.");

        return await GetWarehouseResponseAsync(accountId, warehouse.Id);
    }

    public async Task<WarehouseResponse> UpdateWarehouseAsync(Guid accountId, Guid warehouseId, UpsertWarehouseRequestViewModel request)
    {
        ValidateWarehouseRequest(request);
        var existing = await _warehouseRepository.GetByIdAsync(accountId, warehouseId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Warehouse not found.");

        existing.WarehouseCode = request.WarehouseCode.Trim();
        existing.WarehouseName = request.WarehouseName.Trim();
        existing.Address = request.Address.Trim();
        existing.IsActive = request.IsActive;
        existing.UpdatedAtUtc = DateTime.UtcNow;

        await ExecuteWithConstraintHandling(
            () => _warehouseRepository.UpdateAsync(existing),
            "Warehouse code already exists.",
            "Warehouse cannot be updated because it is referenced by business data.");

        return await GetWarehouseResponseAsync(accountId, warehouseId);
    }

    public async Task DeleteWarehouseAsync(Guid accountId, Guid warehouseId)
    {
        var existing = await _warehouseRepository.GetByIdAsync(accountId, warehouseId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Warehouse not found.");

        await ExecuteWithConstraintHandling(
            () => _warehouseRepository.DeleteAsync(accountId, existing.Id),
            "Warehouse code already exists.",
            "Warehouse cannot be deleted because it is referenced by business data.");
    }

    public async Task<SupplierResponse> CreateSupplierAsync(Guid accountId, UpsertSupplierRequestViewModel request)
    {
        ValidateSupplierRequest(request);

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            SupplierCode = request.SupplierCode.Trim(),
            SupplierName = request.SupplierName.Trim(),
            ContactName = request.ContactName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            UpdatedAtUtc = DateTime.UtcNow
        };

        await ExecuteWithConstraintHandling(
            () => _supplierRepository.AddAsync(supplier),
            "Supplier code already exists.",
            "Supplier cannot be updated because it is referenced by business data.");

        return await GetSupplierResponseAsync(accountId, supplier.Id);
    }

    public async Task<SupplierResponse> UpdateSupplierAsync(Guid accountId, Guid supplierId, UpsertSupplierRequestViewModel request)
    {
        ValidateSupplierRequest(request);
        var existing = await _supplierRepository.GetByIdAsync(accountId, supplierId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Supplier not found.");

        existing.SupplierCode = request.SupplierCode.Trim();
        existing.SupplierName = request.SupplierName.Trim();
        existing.ContactName = request.ContactName.Trim();
        existing.PhoneNumber = request.PhoneNumber.Trim();
        existing.UpdatedAtUtc = DateTime.UtcNow;

        await ExecuteWithConstraintHandling(
            () => _supplierRepository.UpdateAsync(existing),
            "Supplier code already exists.",
            "Supplier cannot be updated because it is referenced by business data.");

        return await GetSupplierResponseAsync(accountId, supplierId);
    }

    public async Task DeleteSupplierAsync(Guid accountId, Guid supplierId)
    {
        var existing = await _supplierRepository.GetByIdAsync(accountId, supplierId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Supplier not found.");

        await ExecuteWithConstraintHandling(
            () => _supplierRepository.DeleteAsync(accountId, existing.Id),
            "Supplier code already exists.",
            "Supplier cannot be deleted because it is referenced by business data.");
    }

    public async Task<ReasonResponse> CreateOrderReasonAsync(Guid accountId, UpsertOrderReasonRequestViewModel request)
    {
        ValidateOrderReasonRequest(request);

        var reason = new OrderReason
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            ReasonCode = request.ReasonCode.Trim(),
            ReasonName = request.ReasonName.Trim(),
            SortOrder = request.SortOrder,
            UpdatedAtUtc = DateTime.UtcNow
        };

        await ExecuteWithConstraintHandling(
            () => _reasonRepository.AddOrderReasonAsync(reason),
            "Order reason code already exists.",
            "Order reason cannot be updated because it is referenced by business data.");

        return await GetOrderReasonResponseAsync(accountId, reason.Id);
    }

    public async Task<ReasonResponse> UpdateOrderReasonAsync(Guid accountId, Guid reasonId, UpsertOrderReasonRequestViewModel request)
    {
        ValidateOrderReasonRequest(request);
        var existing = await _reasonRepository.GetOrderReasonAsync(accountId, reasonId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Order reason not found.");

        existing.ReasonCode = request.ReasonCode.Trim();
        existing.ReasonName = request.ReasonName.Trim();
        existing.SortOrder = request.SortOrder;
        existing.UpdatedAtUtc = DateTime.UtcNow;

        await ExecuteWithConstraintHandling(
            () => _reasonRepository.UpdateOrderReasonAsync(existing),
            "Order reason code already exists.",
            "Order reason cannot be updated because it is referenced by business data.");

        return await GetOrderReasonResponseAsync(accountId, reasonId);
    }

    public async Task DeleteOrderReasonAsync(Guid accountId, Guid reasonId)
    {
        var existing = await _reasonRepository.GetOrderReasonAsync(accountId, reasonId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Order reason not found.");

        await ExecuteWithConstraintHandling(
            () => _reasonRepository.DeleteOrderReasonAsync(accountId, existing.Id),
            "Order reason code already exists.",
            "Order reason cannot be deleted because it is referenced by business data.");
    }

    public async Task<ReasonResponse> CreateInventoryAdjustmentReasonAsync(Guid accountId, UpsertInventoryAdjustmentReasonRequestViewModel request)
    {
        ValidateInventoryAdjustmentReasonRequest(request);

        var reason = new InventoryAdjustmentReason
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            ReasonCode = request.ReasonCode.Trim(),
            ReasonName = request.ReasonName.Trim(),
            AdjustmentType = request.AdjustmentType.Trim().ToUpperInvariant(),
            SortOrder = request.SortOrder,
            UpdatedAtUtc = DateTime.UtcNow
        };

        await ExecuteWithConstraintHandling(
            () => _reasonRepository.AddInventoryAdjustmentReasonAsync(reason),
            "Inventory adjustment reason code already exists.",
            "Inventory adjustment reason cannot be updated because it is referenced by business data.");

        return await GetInventoryAdjustmentReasonResponseAsync(accountId, reason.Id);
    }

    public async Task<ReasonResponse> UpdateInventoryAdjustmentReasonAsync(Guid accountId, Guid reasonId, UpsertInventoryAdjustmentReasonRequestViewModel request)
    {
        ValidateInventoryAdjustmentReasonRequest(request);
        var existing = await _reasonRepository.GetInventoryAdjustmentReasonAsync(accountId, reasonId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Inventory adjustment reason not found.");

        existing.ReasonCode = request.ReasonCode.Trim();
        existing.ReasonName = request.ReasonName.Trim();
        existing.AdjustmentType = request.AdjustmentType.Trim().ToUpperInvariant();
        existing.SortOrder = request.SortOrder;
        existing.UpdatedAtUtc = DateTime.UtcNow;

        await ExecuteWithConstraintHandling(
            () => _reasonRepository.UpdateInventoryAdjustmentReasonAsync(existing),
            "Inventory adjustment reason code already exists.",
            "Inventory adjustment reason cannot be updated because it is referenced by business data.");

        return await GetInventoryAdjustmentReasonResponseAsync(accountId, reasonId);
    }

    public async Task DeleteInventoryAdjustmentReasonAsync(Guid accountId, Guid reasonId)
    {
        var existing = await _reasonRepository.GetInventoryAdjustmentReasonAsync(accountId, reasonId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Inventory adjustment reason not found.");

        await ExecuteWithConstraintHandling(
            () => _reasonRepository.DeleteInventoryAdjustmentReasonAsync(accountId, existing.Id),
            "Inventory adjustment reason code already exists.",
            "Inventory adjustment reason cannot be deleted because it is referenced by business data.");
    }

    private async Task<ProductResponse> GetProductResponseAsync(Guid accountId, Guid productId)
    {
        var product = await _productRepository.GetByIdAsync(accountId, productId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Product not found.");

        return new ProductResponse
        {
            ProductId = product.Id,
            ProductCode = product.ProductCode,
            ProductName = product.ProductName,
            SupplierId = product.SupplierId,
            SupplierName = product.Supplier?.SupplierName ?? string.Empty,
            UnitPrice = product.UnitPrice,
            IsActive = product.IsActive,
            UpdatedAtUtc = product.UpdatedAtUtc
        };
    }

    private async Task<WarehouseResponse> GetWarehouseResponseAsync(Guid accountId, Guid warehouseId)
    {
        var warehouse = await _warehouseRepository.GetByIdAsync(accountId, warehouseId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Warehouse not found.");

        return new WarehouseResponse
        {
            WarehouseId = warehouse.Id,
            WarehouseCode = warehouse.WarehouseCode,
            WarehouseName = warehouse.WarehouseName,
            Address = warehouse.Address,
            IsActive = warehouse.IsActive,
            UpdatedAtUtc = warehouse.UpdatedAtUtc
        };
    }

    private async Task<SupplierResponse> GetSupplierResponseAsync(Guid accountId, Guid supplierId)
    {
        var supplier = await _supplierRepository.GetByIdAsync(accountId, supplierId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Supplier not found.");

        return new SupplierResponse
        {
            SupplierId = supplier.Id,
            SupplierCode = supplier.SupplierCode,
            SupplierName = supplier.SupplierName,
            ContactName = supplier.ContactName,
            PhoneNumber = supplier.PhoneNumber,
            UpdatedAtUtc = supplier.UpdatedAtUtc
        };
    }

    private async Task<ReasonResponse> GetOrderReasonResponseAsync(Guid accountId, Guid reasonId)
    {
        var reason = await _reasonRepository.GetOrderReasonAsync(accountId, reasonId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Order reason not found.");

        return new ReasonResponse
        {
            ReasonId = reason.Id,
            ReasonCode = reason.ReasonCode,
            ReasonName = reason.ReasonName,
            SortOrder = reason.SortOrder,
            UpdatedAtUtc = reason.UpdatedAtUtc
        };
    }

    private async Task<ReasonResponse> GetInventoryAdjustmentReasonResponseAsync(Guid accountId, Guid reasonId)
    {
        var reason = await _reasonRepository.GetInventoryAdjustmentReasonAsync(accountId, reasonId)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Inventory adjustment reason not found.");

        return new ReasonResponse
        {
            ReasonId = reason.Id,
            ReasonCode = reason.ReasonCode,
            ReasonName = reason.ReasonName,
            AdjustmentType = reason.AdjustmentType,
            SortOrder = reason.SortOrder,
            UpdatedAtUtc = reason.UpdatedAtUtc
        };
    }

    private async Task EnsureSupplierExistsAsync(Guid accountId, Guid supplierId)
    {
        var supplier = await _supplierRepository.GetByIdAsync(accountId, supplierId);
        if (supplier is null)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Supplier not found.");
        }
    }

    private static void ValidateProductRequest(UpsertProductRequestViewModel request)
    {
        if (string.IsNullOrWhiteSpace(request.ProductCode))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Product code is required.");
        }

        if (string.IsNullOrWhiteSpace(request.ProductName))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Product name is required.");
        }

        if (request.UnitPrice < 0)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Unit price must be zero or greater.");
        }
    }

    private static void ValidateWarehouseRequest(UpsertWarehouseRequestViewModel request)
    {
        if (string.IsNullOrWhiteSpace(request.WarehouseCode))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Warehouse code is required.");
        }

        if (string.IsNullOrWhiteSpace(request.WarehouseName))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Warehouse name is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Address))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Address is required.");
        }
    }

    private static void ValidateSupplierRequest(UpsertSupplierRequestViewModel request)
    {
        if (string.IsNullOrWhiteSpace(request.SupplierCode))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Supplier code is required.");
        }

        if (string.IsNullOrWhiteSpace(request.SupplierName))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Supplier name is required.");
        }
    }

    private static void ValidateOrderReasonRequest(UpsertOrderReasonRequestViewModel request)
    {
        if (string.IsNullOrWhiteSpace(request.ReasonCode))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Reason code is required.");
        }

        if (string.IsNullOrWhiteSpace(request.ReasonName))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Reason name is required.");
        }
    }

    private static void ValidateInventoryAdjustmentReasonRequest(UpsertInventoryAdjustmentReasonRequestViewModel request)
    {
        if (string.IsNullOrWhiteSpace(request.ReasonCode))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Reason code is required.");
        }

        if (string.IsNullOrWhiteSpace(request.ReasonName))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Reason name is required.");
        }

        var adjustmentType = request.AdjustmentType.Trim().ToUpperInvariant();
        if (adjustmentType is not ("INCREASE" or "DECREASE"))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Adjustment type must be INCREASE or DECREASE.");
        }
    }

    private static async Task ExecuteWithConstraintHandling(
        Func<Task> action,
        string duplicateMessage,
        string referenceMessage)
    {
        try
        {
            await action();
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, duplicateMessage);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, referenceMessage);
        }
    }
}
