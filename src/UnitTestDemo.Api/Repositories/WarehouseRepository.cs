using Npgsql;
using UnitTestDemo.Api.Data;
using UnitTestDemo.Api.Domain;

namespace UnitTestDemo.Api.Repositories;

public sealed class WarehouseRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public WarehouseRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<List<Warehouse>> GetByAccountAsync(Guid accountId)
    {
        const string sql = """
            SELECT id, account_id, warehouse_code, warehouse_name, address, is_active, updated_at_utc
            FROM warehouses
            WHERE account_id = @account_id
            ORDER BY warehouse_code;
            """;

        var warehouses = new List<Warehouse>();
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            warehouses.Add(MapWarehouse(reader));
        }

        return warehouses;
    }

    public async Task<Warehouse?> GetByIdAsync(Guid accountId, Guid warehouseId)
    {
        const string sql = """
            SELECT id, account_id, warehouse_code, warehouse_name, address, is_active, updated_at_utc
            FROM warehouses
            WHERE account_id = @account_id AND id = @warehouse_id
            LIMIT 1;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        command.Parameters.AddWithValue("warehouse_id", warehouseId);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapWarehouse(reader) : null;
    }

    private static Warehouse MapWarehouse(NpgsqlDataReader reader)
    {
        return new Warehouse
        {
            Id = reader.GetGuid("id"),
            AccountId = reader.GetGuid("account_id"),
            WarehouseCode = reader.GetString("warehouse_code"),
            WarehouseName = reader.GetString("warehouse_name"),
            Address = reader.GetString("address"),
            IsActive = reader.GetBoolean("is_active"),
            UpdatedAtUtc = reader.GetDateTime("updated_at_utc")
        };
    }
}
