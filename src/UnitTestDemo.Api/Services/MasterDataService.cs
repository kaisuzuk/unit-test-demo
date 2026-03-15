using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Repositories;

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
}
