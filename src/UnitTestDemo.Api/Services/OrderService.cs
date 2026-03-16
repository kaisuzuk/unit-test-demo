using UnitTestDemo.Api.Domain;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Repositories;
using UnitTestDemo.Api.ViewModels.Requests;

namespace UnitTestDemo.Api.Services;

public sealed class OrderService
{
    private readonly UserRepository _userRepository;
    private readonly SupplierRepository _supplierRepository;
    private readonly WarehouseRepository _warehouseRepository;
    private readonly ProductRepository _productRepository;
    private readonly ReasonRepository _reasonRepository;
    private readonly OrderRepository _orderRepository;
    private readonly OrderPricingCalculator _orderPricingCalculator;

    public OrderService(
        UserRepository userRepository,
        SupplierRepository supplierRepository,
        WarehouseRepository warehouseRepository,
        ProductRepository productRepository,
        ReasonRepository reasonRepository,
        OrderRepository orderRepository,
        OrderPricingCalculator orderPricingCalculator)
    {
        _userRepository = userRepository;
        _supplierRepository = supplierRepository;
        _warehouseRepository = warehouseRepository;
        _productRepository = productRepository;
        _reasonRepository = reasonRepository;
        _orderRepository = orderRepository;
        _orderPricingCalculator = orderPricingCalculator;
    }

    public async Task<List<OrderResponse>> GetOrdersAsync(Guid accountId)
    {
        var orders = await _orderRepository.GetByAccountAsync(accountId);
        return orders.Select(MapOrder).ToList();
    }

    public async Task<OrderResponse> GetOrderAsync(Guid accountId, Guid orderId)
    {
        var order = await _orderRepository.GetByIdAsync(accountId, orderId);
        if (order is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Order not found.");
        }

        return MapOrder(order);
    }

    public async Task<OrderResponse> CreateOrderAsync(Guid accountId, Guid userId, CreateOrderRequestViewModel request)
    {
        if (request.Lines.Count == 0)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "At least one order line is required.");
        }

        var user = await _userRepository.GetByIdAsync(accountId, userId);
        if (user is null)
        {
            throw new ApiException(StatusCodes.Status401Unauthorized, "The current user does not belong to the tenant.");
        }

        var supplier = await _supplierRepository.GetByIdAsync(accountId, request.SupplierId)
            ?? throw new ApiException(StatusCodes.Status400BadRequest, "Supplier not found.");
        var warehouse = await _warehouseRepository.GetByIdAsync(accountId, request.WarehouseId)
            ?? throw new ApiException(StatusCodes.Status400BadRequest, "Warehouse not found.");
        var orderReason = await _reasonRepository.GetOrderReasonAsync(accountId, request.ReasonId)
            ?? throw new ApiException(StatusCodes.Status400BadRequest, "Order reason not found.");

        if (!warehouse.IsActive)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Cannot create orders against an inactive warehouse.");
        }

        var productIds = request.Lines.Select(line => line.ProductId).Distinct().ToList();
        var products = await _productRepository.GetByIdsAsync(accountId, productIds);
        if (products.Count != productIds.Count)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "One or more products were not found.");
        }

        var productsById = products.ToDictionary(product => product.Id);
        var pricingItems = new List<OrderPricingItem>();

        foreach (var line in request.Lines)
        {
            if (line.Quantity <= 0)
            {
                throw new ApiException(StatusCodes.Status400BadRequest, "Order quantities must be greater than zero.");
            }

            var product = productsById[line.ProductId];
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

            pricingItems.Add(new OrderPricingItem(product, line.Quantity));
        }

        var pricingResult = _orderPricingCalculator.Calculate(pricingItems);
        var orderDetails = pricingResult.Lines.Select(line => new OrderDetail
        {
            Id = Guid.NewGuid(),
            ProductId = line.Product.Id,
            Quantity = line.Quantity,
            UnitPrice = line.UnitPrice,
            LineTotal = line.LineTotal,
            Product = line.Product
        }).ToList();

        var order = new Order
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            OrderedByUserId = userId,
            SupplierId = supplier.Id,
            WarehouseId = warehouse.Id,
            OrderReasonId = orderReason.Id,
            OrderNumber = $"PO-{DateTime.UtcNow:yyyyMMddHHmmss}",
            Status = "SUBMITTED",
            Notes = request.Notes.Trim(),
            TotalAmount = pricingResult.TotalAmount,
            OrderedAtUtc = DateTime.UtcNow,
            CreatedAtUtc = DateTime.UtcNow,
            Supplier = supplier,
            Warehouse = warehouse,
            OrderReason = orderReason,
            OrderedByUser = user,
            Details = orderDetails
        };

        foreach (var detail in orderDetails)
        {
            detail.OrderId = order.Id;
        }

        await _orderRepository.AddAsync(order);
        return MapOrder(order);
    }

    private static OrderResponse MapOrder(Order order)
    {
        return new OrderResponse
        {
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            Status = order.Status,
            SupplierId = order.SupplierId,
            SupplierName = order.Supplier?.SupplierName ?? string.Empty,
            WarehouseId = order.WarehouseId,
            WarehouseName = order.Warehouse?.WarehouseName ?? string.Empty,
            ReasonId = order.OrderReasonId,
            ReasonName = order.OrderReason?.ReasonName ?? string.Empty,
            Notes = order.Notes,
            TotalAmount = order.TotalAmount,
            OrderedAtUtc = order.OrderedAtUtc,
            Lines = order.Details.Select(detail => new OrderLineResponse
            {
                ProductId = detail.ProductId,
                ProductCode = detail.Product?.ProductCode ?? string.Empty,
                ProductName = detail.Product?.ProductName ?? string.Empty,
                Quantity = detail.Quantity,
                UnitPrice = detail.UnitPrice,
                LineTotal = detail.LineTotal
            }).ToList()
        };
    }
}
