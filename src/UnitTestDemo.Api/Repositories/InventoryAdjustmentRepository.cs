using Npgsql;
using UnitTestDemo.Api.Data;
using UnitTestDemo.Api.Domain;

namespace UnitTestDemo.Api.Repositories;

public sealed class InventoryAdjustmentRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public InventoryAdjustmentRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task AddAsync(InventoryAdjustment inventoryAdjustment)
    {
        const string sql = """
            INSERT INTO inventory_adjustments (
                id, account_id, adjusted_by_user_id, product_id, warehouse_id, inventory_adjustment_reason_id,
                quantity_delta, unit_cost, reference_number, notes, adjusted_at_utc)
            VALUES (
                @id, @account_id, @adjusted_by_user_id, @product_id, @warehouse_id, @inventory_adjustment_reason_id,
                @quantity_delta, @unit_cost, @reference_number, @notes, @adjusted_at_utc);
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", inventoryAdjustment.Id);
        command.Parameters.AddWithValue("account_id", inventoryAdjustment.AccountId);
        command.Parameters.AddWithValue("adjusted_by_user_id", inventoryAdjustment.AdjustedByUserId);
        command.Parameters.AddWithValue("product_id", inventoryAdjustment.ProductId);
        command.Parameters.AddWithValue("warehouse_id", inventoryAdjustment.WarehouseId);
        command.Parameters.AddWithValue("inventory_adjustment_reason_id", inventoryAdjustment.InventoryAdjustmentReasonId);
        command.Parameters.AddWithValue("quantity_delta", inventoryAdjustment.QuantityDelta);
        command.Parameters.AddWithValue("unit_cost", inventoryAdjustment.UnitCost);
        command.Parameters.AddWithValue("reference_number", inventoryAdjustment.ReferenceNumber);
        command.Parameters.AddWithValue("notes", inventoryAdjustment.Notes);
        command.Parameters.AddWithValue("adjusted_at_utc", inventoryAdjustment.AdjustedAtUtc);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<List<InventoryAdjustment>> GetByAccountAsync(Guid accountId)
    {
        const string sql = """
            SELECT
                ia.id, ia.account_id, ia.adjusted_by_user_id, ia.product_id, ia.warehouse_id,
                ia.inventory_adjustment_reason_id, ia.quantity_delta, ia.unit_cost, ia.reference_number, ia.notes, ia.adjusted_at_utc,
                p.product_code, p.product_name, p.supplier_id, p.is_active AS product_is_active, p.updated_at_utc AS product_updated_at_utc,
                w.warehouse_code, w.warehouse_name, w.address, w.is_active AS warehouse_is_active, w.updated_at_utc AS warehouse_updated_at_utc,
                r.reason_code, r.reason_name, r.adjustment_type, r.sort_order, r.updated_at_utc AS reason_updated_at_utc
            FROM inventory_adjustments ia
            INNER JOIN products p ON p.id = ia.product_id
            INNER JOIN warehouses w ON w.id = ia.warehouse_id
            INNER JOIN inventory_adjustment_reasons r ON r.id = ia.inventory_adjustment_reason_id
            WHERE ia.account_id = @account_id
            ORDER BY ia.adjusted_at_utc DESC;
            """;

        var adjustments = new List<InventoryAdjustment>();
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            adjustments.Add(new InventoryAdjustment
            {
                Id = reader.GetGuid("id"),
                AccountId = reader.GetGuid("account_id"),
                AdjustedByUserId = reader.GetGuid("adjusted_by_user_id"),
                ProductId = reader.GetGuid("product_id"),
                WarehouseId = reader.GetGuid("warehouse_id"),
                InventoryAdjustmentReasonId = reader.GetGuid("inventory_adjustment_reason_id"),
                QuantityDelta = reader.GetInt32("quantity_delta"),
                UnitCost = reader.GetDecimal("unit_cost"),
                ReferenceNumber = reader.GetString("reference_number"),
                Notes = reader.GetString("notes"),
                AdjustedAtUtc = reader.GetDateTime("adjusted_at_utc"),
                Product = new Product
                {
                    Id = reader.GetGuid("product_id"),
                    AccountId = accountId,
                    ProductCode = reader.GetString("product_code"),
                    ProductName = reader.GetString("product_name"),
                    SupplierId = reader.GetGuid("supplier_id"),
                    IsActive = reader.GetBoolean("product_is_active"),
                    UpdatedAtUtc = reader.GetDateTime("product_updated_at_utc")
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
                InventoryAdjustmentReason = new InventoryAdjustmentReason
                {
                    Id = reader.GetGuid("inventory_adjustment_reason_id"),
                    AccountId = accountId,
                    ReasonCode = reader.GetString("reason_code"),
                    ReasonName = reader.GetString("reason_name"),
                    AdjustmentType = reader.GetString("adjustment_type"),
                    SortOrder = reader.GetInt32("sort_order"),
                    UpdatedAtUtc = reader.GetDateTime("reason_updated_at_utc")
                }
            });
        }

        return adjustments;
    }

    public async Task<int> GetCurrentBalanceAsync(Guid accountId, Guid productId, Guid warehouseId)
    {
        const string sql = """
            SELECT COALESCE(SUM(quantity_delta), 0)
            FROM inventory_adjustments
            WHERE account_id = @account_id
              AND product_id = @product_id
              AND warehouse_id = @warehouse_id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        command.Parameters.AddWithValue("product_id", productId);
        command.Parameters.AddWithValue("warehouse_id", warehouseId);
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }
}
