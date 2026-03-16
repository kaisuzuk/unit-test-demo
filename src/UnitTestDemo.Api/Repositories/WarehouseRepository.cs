using Npgsql;
using UnitTestDemo.Api.Data;
using UnitTestDemo.Api.Domain;

namespace UnitTestDemo.Api.Repositories;

public sealed class WarehouseRepository : IWarehouseRepository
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

    public async Task AddAsync(Warehouse warehouse)
    {
        const string sql = """
            INSERT INTO warehouses (id, account_id, warehouse_code, warehouse_name, address, is_active, updated_at_utc)
            VALUES (@id, @account_id, @warehouse_code, @warehouse_name, @address, @is_active, @updated_at_utc);
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", warehouse.Id);
        command.Parameters.AddWithValue("account_id", warehouse.AccountId);
        command.Parameters.AddWithValue("warehouse_code", warehouse.WarehouseCode);
        command.Parameters.AddWithValue("warehouse_name", warehouse.WarehouseName);
        command.Parameters.AddWithValue("address", warehouse.Address);
        command.Parameters.AddWithValue("is_active", warehouse.IsActive);
        command.Parameters.AddWithValue("updated_at_utc", warehouse.UpdatedAtUtc);
        await command.ExecuteNonQueryAsync();
    }

    public async Task UpdateAsync(Warehouse warehouse)
    {
        const string sql = """
            UPDATE warehouses
            SET warehouse_code = @warehouse_code,
                warehouse_name = @warehouse_name,
                address = @address,
                is_active = @is_active,
                updated_at_utc = @updated_at_utc
            WHERE account_id = @account_id AND id = @id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", warehouse.Id);
        command.Parameters.AddWithValue("account_id", warehouse.AccountId);
        command.Parameters.AddWithValue("warehouse_code", warehouse.WarehouseCode);
        command.Parameters.AddWithValue("warehouse_name", warehouse.WarehouseName);
        command.Parameters.AddWithValue("address", warehouse.Address);
        command.Parameters.AddWithValue("is_active", warehouse.IsActive);
        command.Parameters.AddWithValue("updated_at_utc", warehouse.UpdatedAtUtc);
        await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(Guid accountId, Guid warehouseId)
    {
        const string sql = """
            DELETE FROM warehouses
            WHERE account_id = @account_id AND id = @warehouse_id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        command.Parameters.AddWithValue("warehouse_id", warehouseId);
        await command.ExecuteNonQueryAsync();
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
