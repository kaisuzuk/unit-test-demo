using UnitTestDemo.Api.Domain;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Repositories;
using UnitTestDemo.Api.ViewModels.Requests;

namespace UnitTestDemo.Api.Services;

public sealed class InventoryService
{
    private readonly ProductRepository _productRepository;
    private readonly WarehouseRepository _warehouseRepository;
    private readonly ReasonRepository _reasonRepository;
    private readonly InventoryAdjustmentRepository _inventoryAdjustmentRepository;

    public InventoryService(
        ProductRepository productRepository,
        WarehouseRepository warehouseRepository,
        ReasonRepository reasonRepository,
        InventoryAdjustmentRepository inventoryAdjustmentRepository)
    {
        _productRepository = productRepository;
        _warehouseRepository = warehouseRepository;
        _reasonRepository = reasonRepository;
        _inventoryAdjustmentRepository = inventoryAdjustmentRepository;
    }

    public async Task<List<InventoryAdjustmentResponse>> GetAdjustmentsAsync(Guid accountId)
    {
        var adjustments = await _inventoryAdjustmentRepository.GetByAccountAsync(accountId);
        var balances = new Dictionary<(Guid ProductId, Guid WarehouseId), int>();
        var orderedAdjustments = adjustments.OrderBy(adjustment => adjustment.AdjustedAtUtc).ToList();

        foreach (var adjustment in orderedAdjustments)
        {
            var key = (adjustment.ProductId, adjustment.WarehouseId);
            balances[key] = balances.GetValueOrDefault(key) + adjustment.QuantityDelta;
        }

        return adjustments.Select(adjustment =>
        {
            var key = (adjustment.ProductId, adjustment.WarehouseId);
            return MapAdjustment(adjustment, balances[key]);
        }).ToList();
    }

    public async Task<InventoryAdjustmentResponse> CreateAdjustmentAsync(Guid accountId, Guid userId, CreateInventoryAdjustmentRequestViewModel request)
    {
        if (request.Quantity <= 0)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Adjustment quantity must be greater than zero.");
        }

        var product = await _productRepository.GetByIdAsync(accountId, request.ProductId)
            ?? throw new ApiException(StatusCodes.Status400BadRequest, "Product not found.");
        var warehouse = await _warehouseRepository.GetByIdAsync(accountId, request.WarehouseId)
            ?? throw new ApiException(StatusCodes.Status400BadRequest, "Warehouse not found.");
        var reason = await _reasonRepository.GetInventoryAdjustmentReasonAsync(accountId, request.ReasonId)
            ?? throw new ApiException(StatusCodes.Status400BadRequest, "Inventory adjustment reason not found.");

        if (!product.IsActive)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Cannot adjust an inactive product.");
        }

        if (!warehouse.IsActive)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Cannot adjust stock in an inactive warehouse.");
        }

        var signedQuantity = reason.AdjustmentType.Equals("DECREASE", StringComparison.OrdinalIgnoreCase)
            ? -request.Quantity
            : request.Quantity;

        var currentBalance = await _inventoryAdjustmentRepository.GetCurrentBalanceAsync(accountId, request.ProductId, request.WarehouseId);
        if (currentBalance + signedQuantity < 0)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Inventory cannot drop below zero.");
        }

        var adjustment = new InventoryAdjustment
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            AdjustedByUserId = userId,
            ProductId = product.Id,
            WarehouseId = warehouse.Id,
            InventoryAdjustmentReasonId = reason.Id,
            QuantityDelta = signedQuantity,
            UnitCost = request.UnitCost > 0 ? request.UnitCost : product.UnitPrice,
            ReferenceNumber = request.ReferenceNumber.Trim(),
            Notes = request.Notes.Trim(),
            AdjustedAtUtc = DateTime.UtcNow,
            Product = product,
            Warehouse = warehouse,
            InventoryAdjustmentReason = reason
        };

        await _inventoryAdjustmentRepository.AddAsync(adjustment);
        return MapAdjustment(adjustment, currentBalance + signedQuantity);
    }

    private static InventoryAdjustmentResponse MapAdjustment(InventoryAdjustment adjustment, int balanceAfterAdjustment)
    {
        return new InventoryAdjustmentResponse
        {
            InventoryAdjustmentId = adjustment.Id,
            ProductId = adjustment.ProductId,
            ProductCode = adjustment.Product?.ProductCode ?? string.Empty,
            ProductName = adjustment.Product?.ProductName ?? string.Empty,
            WarehouseId = adjustment.WarehouseId,
            WarehouseName = adjustment.Warehouse?.WarehouseName ?? string.Empty,
            ReasonId = adjustment.InventoryAdjustmentReasonId,
            ReasonName = adjustment.InventoryAdjustmentReason?.ReasonName ?? string.Empty,
            AdjustmentType = adjustment.InventoryAdjustmentReason?.AdjustmentType ?? string.Empty,
            QuantityDelta = adjustment.QuantityDelta,
            BalanceAfterAdjustment = balanceAfterAdjustment,
            UnitCost = adjustment.UnitCost,
            ReferenceNumber = adjustment.ReferenceNumber,
            Notes = adjustment.Notes,
            AdjustedAtUtc = adjustment.AdjustedAtUtc
        };
    }
}
