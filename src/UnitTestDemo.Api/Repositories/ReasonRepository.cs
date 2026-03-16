using Npgsql;
using UnitTestDemo.Api.Data;
using UnitTestDemo.Api.Domain;

namespace UnitTestDemo.Api.Repositories;

public sealed class ReasonRepository : IReasonRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ReasonRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<List<OrderReason>> GetOrderReasonsAsync(Guid accountId)
    {
        const string sql = """
            SELECT id, account_id, reason_code, reason_name, sort_order, updated_at_utc
            FROM order_reasons
            WHERE account_id = @account_id
            ORDER BY sort_order;
            """;

        var reasons = new List<OrderReason>();
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            reasons.Add(new OrderReason
            {
                Id = reader.GetGuid("id"),
                AccountId = reader.GetGuid("account_id"),
                ReasonCode = reader.GetString("reason_code"),
                ReasonName = reader.GetString("reason_name"),
                SortOrder = reader.GetInt32("sort_order"),
                UpdatedAtUtc = reader.GetDateTime("updated_at_utc")
            });
        }

        return reasons;
    }

    public async Task<List<InventoryAdjustmentReason>> GetInventoryAdjustmentReasonsAsync(Guid accountId)
    {
        const string sql = """
            SELECT id, account_id, reason_code, reason_name, adjustment_type, sort_order, updated_at_utc
            FROM inventory_adjustment_reasons
            WHERE account_id = @account_id
            ORDER BY sort_order;
            """;

        var reasons = new List<InventoryAdjustmentReason>();
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            reasons.Add(new InventoryAdjustmentReason
            {
                Id = reader.GetGuid("id"),
                AccountId = reader.GetGuid("account_id"),
                ReasonCode = reader.GetString("reason_code"),
                ReasonName = reader.GetString("reason_name"),
                AdjustmentType = reader.GetString("adjustment_type"),
                SortOrder = reader.GetInt32("sort_order"),
                UpdatedAtUtc = reader.GetDateTime("updated_at_utc")
            });
        }

        return reasons;
    }

    public async Task<OrderReason?> GetOrderReasonAsync(Guid accountId, Guid reasonId)
    {
        const string sql = """
            SELECT id, account_id, reason_code, reason_name, sort_order, updated_at_utc
            FROM order_reasons
            WHERE account_id = @account_id AND id = @reason_id
            LIMIT 1;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        command.Parameters.AddWithValue("reason_id", reasonId);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new OrderReason
            {
                Id = reader.GetGuid("id"),
                AccountId = reader.GetGuid("account_id"),
                ReasonCode = reader.GetString("reason_code"),
                ReasonName = reader.GetString("reason_name"),
                SortOrder = reader.GetInt32("sort_order"),
                UpdatedAtUtc = reader.GetDateTime("updated_at_utc")
            }
            : null;
    }

    public async Task<InventoryAdjustmentReason?> GetInventoryAdjustmentReasonAsync(Guid accountId, Guid reasonId)
    {
        const string sql = """
            SELECT id, account_id, reason_code, reason_name, adjustment_type, sort_order, updated_at_utc
            FROM inventory_adjustment_reasons
            WHERE account_id = @account_id AND id = @reason_id
            LIMIT 1;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        command.Parameters.AddWithValue("reason_id", reasonId);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new InventoryAdjustmentReason
            {
                Id = reader.GetGuid("id"),
                AccountId = reader.GetGuid("account_id"),
                ReasonCode = reader.GetString("reason_code"),
                ReasonName = reader.GetString("reason_name"),
                AdjustmentType = reader.GetString("adjustment_type"),
                SortOrder = reader.GetInt32("sort_order"),
                UpdatedAtUtc = reader.GetDateTime("updated_at_utc")
            }
            : null;
    }

    public async Task AddOrderReasonAsync(OrderReason reason)
    {
        const string sql = """
            INSERT INTO order_reasons (id, account_id, reason_code, reason_name, sort_order, updated_at_utc)
            VALUES (@id, @account_id, @reason_code, @reason_name, @sort_order, @updated_at_utc);
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", reason.Id);
        command.Parameters.AddWithValue("account_id", reason.AccountId);
        command.Parameters.AddWithValue("reason_code", reason.ReasonCode);
        command.Parameters.AddWithValue("reason_name", reason.ReasonName);
        command.Parameters.AddWithValue("sort_order", reason.SortOrder);
        command.Parameters.AddWithValue("updated_at_utc", reason.UpdatedAtUtc);
        await command.ExecuteNonQueryAsync();
    }

    public async Task UpdateOrderReasonAsync(OrderReason reason)
    {
        const string sql = """
            UPDATE order_reasons
            SET reason_code = @reason_code,
                reason_name = @reason_name,
                sort_order = @sort_order,
                updated_at_utc = @updated_at_utc
            WHERE account_id = @account_id AND id = @id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", reason.Id);
        command.Parameters.AddWithValue("account_id", reason.AccountId);
        command.Parameters.AddWithValue("reason_code", reason.ReasonCode);
        command.Parameters.AddWithValue("reason_name", reason.ReasonName);
        command.Parameters.AddWithValue("sort_order", reason.SortOrder);
        command.Parameters.AddWithValue("updated_at_utc", reason.UpdatedAtUtc);
        await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteOrderReasonAsync(Guid accountId, Guid reasonId)
    {
        const string sql = """
            DELETE FROM order_reasons
            WHERE account_id = @account_id AND id = @reason_id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        command.Parameters.AddWithValue("reason_id", reasonId);
        await command.ExecuteNonQueryAsync();
    }

    public async Task AddInventoryAdjustmentReasonAsync(InventoryAdjustmentReason reason)
    {
        const string sql = """
            INSERT INTO inventory_adjustment_reasons (id, account_id, reason_code, reason_name, adjustment_type, sort_order, updated_at_utc)
            VALUES (@id, @account_id, @reason_code, @reason_name, @adjustment_type, @sort_order, @updated_at_utc);
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", reason.Id);
        command.Parameters.AddWithValue("account_id", reason.AccountId);
        command.Parameters.AddWithValue("reason_code", reason.ReasonCode);
        command.Parameters.AddWithValue("reason_name", reason.ReasonName);
        command.Parameters.AddWithValue("adjustment_type", reason.AdjustmentType);
        command.Parameters.AddWithValue("sort_order", reason.SortOrder);
        command.Parameters.AddWithValue("updated_at_utc", reason.UpdatedAtUtc);
        await command.ExecuteNonQueryAsync();
    }

    public async Task UpdateInventoryAdjustmentReasonAsync(InventoryAdjustmentReason reason)
    {
        const string sql = """
            UPDATE inventory_adjustment_reasons
            SET reason_code = @reason_code,
                reason_name = @reason_name,
                adjustment_type = @adjustment_type,
                sort_order = @sort_order,
                updated_at_utc = @updated_at_utc
            WHERE account_id = @account_id AND id = @id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", reason.Id);
        command.Parameters.AddWithValue("account_id", reason.AccountId);
        command.Parameters.AddWithValue("reason_code", reason.ReasonCode);
        command.Parameters.AddWithValue("reason_name", reason.ReasonName);
        command.Parameters.AddWithValue("adjustment_type", reason.AdjustmentType);
        command.Parameters.AddWithValue("sort_order", reason.SortOrder);
        command.Parameters.AddWithValue("updated_at_utc", reason.UpdatedAtUtc);
        await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteInventoryAdjustmentReasonAsync(Guid accountId, Guid reasonId)
    {
        const string sql = """
            DELETE FROM inventory_adjustment_reasons
            WHERE account_id = @account_id AND id = @reason_id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        command.Parameters.AddWithValue("reason_id", reasonId);
        await command.ExecuteNonQueryAsync();
    }
}
