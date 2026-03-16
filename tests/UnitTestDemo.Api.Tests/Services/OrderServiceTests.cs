using UnitTestDemo.Api;
using UnitTestDemo.Api.Domain;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Repositories;
using UnitTestDemo.Api.Services;
using UnitTestDemo.Api.ViewModels.Requests;
using Xunit;

namespace UnitTestDemo.Api.Tests.Services;

public sealed class OrderServiceTests
{
    [Fact]
    public async Task CreateOrderAsync_EmptyLines_ThrowsApiException()
    {
        // 明細が1件もない注文要求はユースケースの入口で拒否されることを検証する。
        // Arrange
        var service = CreateService();
        var request = new CreateOrderRequestViewModel
        {
            SupplierId = Guid.NewGuid(),
            WarehouseId = Guid.NewGuid(),
            ReasonId = Guid.NewGuid(),
            Lines = new List<CreateOrderLineRequestViewModel>()
        };

        // Act
        var exception = await Assert.ThrowsAsync<ApiException>(() =>
            service.CreateOrderAsync(Guid.NewGuid(), Guid.NewGuid(), request));

        // Assert
        Assert.Equal("At least one order line is required.", exception.Message);
    }

    [Fact]
    public async Task CreateOrderAsync_CurrentUserMissing_ThrowsApiException()
    {
        // 現在ユーザーがテナントに属さない場合は注文作成できないことを検証する。
        // Arrange
        var service = CreateService();
        var request = CreateValidRequest(Guid.NewGuid());

        // Act
        var exception = await Assert.ThrowsAsync<ApiException>(() =>
            service.CreateOrderAsync(Guid.NewGuid(), Guid.NewGuid(), request));

        // Assert
        Assert.Equal("The current user does not belong to the tenant.", exception.Message);
    }

    [Fact]
    public async Task CreateOrderAsync_ProductCountMismatch_ThrowsApiException()
    {
        // 要求した商品数と取得できた商品数が一致しない場合は注文作成が失敗することを検証する。
        // Arrange
        var accountId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var supplier = CreateSupplier();
        var warehouse = CreateWarehouse(isActive: true);
        var reason = CreateOrderReason();

        var userRepository = new FakeUserRepository(CreateUser(accountId, userId));
        var supplierRepository = new FakeSupplierRepository(supplier);
        var warehouseRepository = new FakeWarehouseRepository(warehouse);
        var productRepository = new FakeProductRepository();
        var reasonRepository = new FakeReasonRepository(reason);
        var orderRepository = new FakeOrderRepository();

        var service = CreateService(
            userRepository,
            supplierRepository,
            warehouseRepository,
            productRepository,
            reasonRepository,
            orderRepository);

        var request = new CreateOrderRequestViewModel
        {
            SupplierId = supplier.Id,
            WarehouseId = warehouse.Id,
            ReasonId = reason.Id,
            Notes = "test",
            Lines = new List<CreateOrderLineRequestViewModel>
            {
                new() { ProductId = Guid.NewGuid(), Quantity = 1 }
            }
        };

        // Act
        var exception = await Assert.ThrowsAsync<ApiException>(() =>
            service.CreateOrderAsync(accountId, userId, request));

        // Assert
        Assert.Equal("One or more products were not found.", exception.Message);
    }

    [Fact]
    public async Task CreateOrderAsync_Success_SavesOrderAndReturnsResponse()
    {
        // 正常系では注文が保存され、レスポンスに合計金額と明細情報が反映されることを検証する。
        // Arrange
        var accountId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var supplier = CreateSupplier();
        var warehouse = CreateWarehouse(isActive: true);
        var reason = CreateOrderReason();
        var product1 = CreateProduct(supplier.Id, "PRD-100", 120m, isActive: true);
        var product2 = CreateProduct(supplier.Id, "PRD-200", 80m, isActive: true);

        var userRepository = new FakeUserRepository(CreateUser(accountId, userId));
        var supplierRepository = new FakeSupplierRepository(supplier);
        var warehouseRepository = new FakeWarehouseRepository(warehouse);
        var productRepository = new FakeProductRepository(product1, product2);
        var reasonRepository = new FakeReasonRepository(reason);
        var orderRepository = new FakeOrderRepository();

        var service = CreateService(
            userRepository,
            supplierRepository,
            warehouseRepository,
            productRepository,
            reasonRepository,
            orderRepository);

        var request = new CreateOrderRequestViewModel
        {
            SupplierId = supplier.Id,
            WarehouseId = warehouse.Id,
            ReasonId = reason.Id,
            Notes = "restock",
            Lines = new List<CreateOrderLineRequestViewModel>
            {
                new() { ProductId = product1.Id, Quantity = 2 },
                new() { ProductId = product2.Id, Quantity = 3 }
            }
        };

        // Act
        var response = await service.CreateOrderAsync(accountId, userId, request);

        // Assert
        Assert.NotNull(orderRepository.LastAddedOrder);
        Assert.Equal("SUBMITTED", response.Status);
        Assert.Equal(480m, response.TotalAmount);
        Assert.Equal(2, response.Lines.Count);
        Assert.All(orderRepository.LastAddedOrder!.Details, detail => Assert.Equal(orderRepository.LastAddedOrder.Id, detail.OrderId));
    }

    private static OrderService CreateService(
        IUserRepository? userRepository = null,
        ISupplierRepository? supplierRepository = null,
        IWarehouseRepository? warehouseRepository = null,
        IProductRepository? productRepository = null,
        IReasonRepository? reasonRepository = null,
        IOrderRepository? orderRepository = null)
    {
        return new OrderService(
            userRepository ?? new FakeUserRepository(),
            supplierRepository ?? new FakeSupplierRepository(),
            warehouseRepository ?? new FakeWarehouseRepository(),
            productRepository ?? new FakeProductRepository(),
            reasonRepository ?? new FakeReasonRepository(),
            orderRepository ?? new FakeOrderRepository(),
            new OrderPlacementPolicy(),
            new OrderPricingCalculator());
    }

    private static CreateOrderRequestViewModel CreateValidRequest(Guid productId)
    {
        return new CreateOrderRequestViewModel
        {
            SupplierId = Guid.NewGuid(),
            WarehouseId = Guid.NewGuid(),
            ReasonId = Guid.NewGuid(),
            Notes = "test",
            Lines = new List<CreateOrderLineRequestViewModel>
            {
                new() { ProductId = productId, Quantity = 1 }
            }
        };
    }

    private static User CreateUser(Guid accountId, Guid userId)
    {
        return new User
        {
            Id = userId,
            AccountId = accountId,
            Email = "buyer@demo.local",
            DisplayName = "Buyer",
            IsActive = true,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    private static Supplier CreateSupplier()
    {
        return new Supplier
        {
            Id = Guid.NewGuid(),
            AccountId = Guid.NewGuid(),
            SupplierCode = "SUP-001",
            SupplierName = "Supplier",
            ContactName = "Test",
            PhoneNumber = "000",
            UpdatedAtUtc = DateTime.UtcNow
        };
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

    private static OrderReason CreateOrderReason()
    {
        return new OrderReason
        {
            Id = Guid.NewGuid(),
            AccountId = Guid.NewGuid(),
            ReasonCode = "RESTOCK",
            ReasonName = "Restock",
            SortOrder = 1,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    private static Product CreateProduct(Guid supplierId, string productCode, decimal unitPrice, bool isActive)
    {
        return new Product
        {
            Id = Guid.NewGuid(),
            AccountId = Guid.NewGuid(),
            SupplierId = supplierId,
            ProductCode = productCode,
            ProductName = productCode,
            UnitPrice = unitPrice,
            IsActive = isActive,
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    private sealed class FakeUserRepository(params User[] users) : IUserRepository
    {
        private readonly List<User> _users = users.ToList();

        public Task<User?> GetByIdAsync(Guid accountId, Guid userId)
        {
            return Task.FromResult(_users.SingleOrDefault(user => user.AccountId == accountId && user.Id == userId));
        }
    }

    private sealed class FakeSupplierRepository(params Supplier[] suppliers) : ISupplierRepository
    {
        private readonly List<Supplier> _suppliers = suppliers.ToList();

        public Task<Supplier?> GetByIdAsync(Guid accountId, Guid supplierId)
        {
            return Task.FromResult(_suppliers.SingleOrDefault(supplier => supplier.Id == supplierId));
        }
    }

    private sealed class FakeWarehouseRepository(params Warehouse[] warehouses) : IWarehouseRepository
    {
        private readonly List<Warehouse> _warehouses = warehouses.ToList();

        public Task<Warehouse?> GetByIdAsync(Guid accountId, Guid warehouseId)
        {
            return Task.FromResult(_warehouses.SingleOrDefault(warehouse => warehouse.Id == warehouseId));
        }
    }

    private sealed class FakeProductRepository(params Product[] products) : IProductRepository
    {
        private readonly List<Product> _products = products.ToList();

        public Task<List<Product>> GetByIdsAsync(Guid accountId, IReadOnlyCollection<Guid> productIds)
        {
            return Task.FromResult(_products.Where(product => productIds.Contains(product.Id)).ToList());
        }
    }

    private sealed class FakeReasonRepository(params OrderReason[] reasons) : IReasonRepository
    {
        private readonly List<OrderReason> _reasons = reasons.ToList();

        public Task<OrderReason?> GetOrderReasonAsync(Guid accountId, Guid reasonId)
        {
            return Task.FromResult(_reasons.SingleOrDefault(reason => reason.Id == reasonId));
        }
    }

    private sealed class FakeOrderRepository : IOrderRepository
    {
        public Order? LastAddedOrder { get; private set; }

        public Task AddAsync(Order order)
        {
            LastAddedOrder = order;
            return Task.CompletedTask;
        }

        public Task<List<Order>> GetByAccountAsync(Guid accountId)
        {
            return Task.FromResult(new List<Order>());
        }

        public Task<Order?> GetByIdAsync(Guid accountId, Guid orderId)
        {
            return Task.FromResult<Order?>(null);
        }
    }
}
