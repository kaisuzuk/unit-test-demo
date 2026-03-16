using UnitTestDemo.Api.Domain;

namespace UnitTestDemo.Api.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid accountId, Guid userId);
}

public interface ISupplierRepository
{
    Task<Supplier?> GetByIdAsync(Guid accountId, Guid supplierId);
}

public interface IWarehouseRepository
{
    Task<Warehouse?> GetByIdAsync(Guid accountId, Guid warehouseId);
}

public interface IProductRepository
{
    Task<List<Product>> GetByIdsAsync(Guid accountId, IReadOnlyCollection<Guid> productIds);
}

public interface IReasonRepository
{
    Task<OrderReason?> GetOrderReasonAsync(Guid accountId, Guid reasonId);
}

public interface IOrderRepository
{
    Task AddAsync(Order order);

    Task<List<Order>> GetByAccountAsync(Guid accountId);

    Task<Order?> GetByIdAsync(Guid accountId, Guid orderId);
}
