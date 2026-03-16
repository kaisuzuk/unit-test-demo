using Npgsql;
using UnitTestDemo.Api.Data;
using UnitTestDemo.Api.Domain;

namespace UnitTestDemo.Api.Repositories;

public sealed class OrderRepository : IOrderRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public OrderRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task AddAsync(Order order)
    {
        const string orderSql = """
            INSERT INTO orders (
                id, account_id, ordered_by_user_id, supplier_id, warehouse_id, order_reason_id,
                order_number, status, notes, total_amount, ordered_at_utc, created_at_utc)
            VALUES (
                @id, @account_id, @ordered_by_user_id, @supplier_id, @warehouse_id, @order_reason_id,
                @order_number, @status, @notes, @total_amount, @ordered_at_utc, @created_at_utc);
            """;

        const string detailSql = """
            INSERT INTO order_details (id, order_id, product_id, quantity, unit_price, line_total)
            VALUES (@id, @order_id, @product_id, @quantity, @unit_price, @line_total);
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await using (var command = new NpgsqlCommand(orderSql, connection, transaction))
        {
            command.Parameters.AddWithValue("id", order.Id);
            command.Parameters.AddWithValue("account_id", order.AccountId);
            command.Parameters.AddWithValue("ordered_by_user_id", order.OrderedByUserId);
            command.Parameters.AddWithValue("supplier_id", order.SupplierId);
            command.Parameters.AddWithValue("warehouse_id", order.WarehouseId);
            command.Parameters.AddWithValue("order_reason_id", order.OrderReasonId);
            command.Parameters.AddWithValue("order_number", order.OrderNumber);
            command.Parameters.AddWithValue("status", order.Status);
            command.Parameters.AddWithValue("notes", order.Notes);
            command.Parameters.AddWithValue("total_amount", order.TotalAmount);
            command.Parameters.AddWithValue("ordered_at_utc", order.OrderedAtUtc);
            command.Parameters.AddWithValue("created_at_utc", order.CreatedAtUtc);
            await command.ExecuteNonQueryAsync();
        }

        foreach (var detail in order.Details)
        {
            await using var detailCommand = new NpgsqlCommand(detailSql, connection, transaction);
            detailCommand.Parameters.AddWithValue("id", detail.Id);
            detailCommand.Parameters.AddWithValue("order_id", order.Id);
            detailCommand.Parameters.AddWithValue("product_id", detail.ProductId);
            detailCommand.Parameters.AddWithValue("quantity", detail.Quantity);
            detailCommand.Parameters.AddWithValue("unit_price", detail.UnitPrice);
            detailCommand.Parameters.AddWithValue("line_total", detail.LineTotal);
            await detailCommand.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
    }

    public Task<List<Order>> GetByAccountAsync(Guid accountId)
    {
        return QueryOrdersAsync(accountId, null);
    }

    public async Task<Order?> GetByIdAsync(Guid accountId, Guid orderId)
    {
        return (await QueryOrdersAsync(accountId, orderId)).SingleOrDefault();
    }

    private async Task<List<Order>> QueryOrdersAsync(Guid accountId, Guid? orderId)
    {
        const string baseSql = """
            SELECT
                o.id AS order_id, o.account_id, o.ordered_by_user_id, o.supplier_id, o.warehouse_id, o.order_reason_id,
                o.order_number, o.status, o.notes, o.total_amount, o.ordered_at_utc, o.created_at_utc,
                s.supplier_code, s.supplier_name, s.contact_name, s.phone_number, s.updated_at_utc AS supplier_updated_at_utc,
                w.warehouse_code, w.warehouse_name, w.address, w.is_active AS warehouse_is_active, w.updated_at_utc AS warehouse_updated_at_utc,
                r.reason_code, r.reason_name, r.sort_order, r.updated_at_utc AS reason_updated_at_utc,
                od.id AS order_detail_id, od.product_id, od.quantity, od.unit_price, od.line_total,
                p.product_code, p.product_name, p.is_active AS product_is_active, p.updated_at_utc AS product_updated_at_utc
            FROM orders o
            INNER JOIN suppliers s ON s.id = o.supplier_id
            INNER JOIN warehouses w ON w.id = o.warehouse_id
            INNER JOIN order_reasons r ON r.id = o.order_reason_id
            LEFT JOIN order_details od ON od.order_id = o.id
            LEFT JOIN products p ON p.id = od.product_id
            WHERE o.account_id = @account_id
            ORDER BY o.ordered_at_utc DESC, od.id;
            """;

        var sql = orderId.HasValue
            ? baseSql.Replace(
                "WHERE o.account_id = @account_id",
                "WHERE o.account_id = @account_id AND o.id = @order_id")
            : baseSql;

        var orders = new Dictionary<Guid, Order>();
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        if (orderId.HasValue)
        {
            command.Parameters.AddWithValue("order_id", orderId.Value);
        }

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var currentOrderId = reader.GetGuid("order_id");
            if (!orders.TryGetValue(currentOrderId, out var order))
            {
                order = new Order
                {
                    Id = currentOrderId,
                    AccountId = reader.GetGuid("account_id"),
                    OrderedByUserId = reader.GetGuid("ordered_by_user_id"),
                    SupplierId = reader.GetGuid("supplier_id"),
                    WarehouseId = reader.GetGuid("warehouse_id"),
                    OrderReasonId = reader.GetGuid("order_reason_id"),
                    OrderNumber = reader.GetString("order_number"),
                    Status = reader.GetString("status"),
                    Notes = reader.GetString("notes"),
                    TotalAmount = reader.GetDecimal("total_amount"),
                    OrderedAtUtc = reader.GetDateTime("ordered_at_utc"),
                    CreatedAtUtc = reader.GetDateTime("created_at_utc"),
                    Supplier = new Supplier
                    {
                        Id = reader.GetGuid("supplier_id"),
                        AccountId = accountId,
                        SupplierCode = reader.GetString("supplier_code"),
                        SupplierName = reader.GetString("supplier_name"),
                        ContactName = reader.GetString("contact_name"),
                        PhoneNumber = reader.GetString("phone_number"),
                        UpdatedAtUtc = reader.GetDateTime("supplier_updated_at_utc")
                    },
                    Warehouse = new Warehouse
                    {
                        Id = reader.GetGuid("warehouse_id"),
                        AccountId = accountId,
                        WarehouseCode = reader.GetString("warehouse_code"),
                        WarehouseName = reader.GetString("warehouse_name"),
                        Address = reader.GetString("address"),
                        IsActive = reader.GetBoolean("warehouse_is_active"),
                        UpdatedAtUtc = reader.GetDateTime("warehouse_updated_at_utc")
                    },
                    OrderReason = new OrderReason
                    {
                        Id = reader.GetGuid("order_reason_id"),
                        AccountId = accountId,
                        ReasonCode = reader.GetString("reason_code"),
                        ReasonName = reader.GetString("reason_name"),
                        SortOrder = reader.GetInt32("sort_order"),
                        UpdatedAtUtc = reader.GetDateTime("reason_updated_at_utc")
                    }
                };

                orders[currentOrderId] = order;
            }

            if (!reader.IsDBNull(reader.GetOrdinal("order_detail_id")))
            {
                order.Details.Add(new OrderDetail
                {
                    Id = reader.GetGuid("order_detail_id"),
                    OrderId = currentOrderId,
                    ProductId = reader.GetGuid("product_id"),
                    Quantity = reader.GetInt32("quantity"),
                    UnitPrice = reader.GetDecimal("unit_price"),
                    LineTotal = reader.GetDecimal("line_total"),
                    Product = new Product
                    {
                        Id = reader.GetGuid("product_id"),
                        AccountId = accountId,
                        ProductCode = reader.GetString("product_code"),
                        ProductName = reader.GetString("product_name"),
                        SupplierId = reader.GetGuid("supplier_id"),
                        IsActive = reader.GetBoolean("product_is_active"),
                        UpdatedAtUtc = reader.GetDateTime("product_updated_at_utc")
                    }
                });
            }
        }

        return orders.Values.ToList();
    }
}
