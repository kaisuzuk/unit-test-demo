using Npgsql;
using UnitTestDemo.Api.Data;
using UnitTestDemo.Api.Domain;

namespace UnitTestDemo.Api.Repositories;

public sealed class SupplierRepository : ISupplierRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public SupplierRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<List<Supplier>> GetByAccountAsync(Guid accountId)
    {
        const string sql = """
            SELECT id, account_id, supplier_code, supplier_name, contact_name, phone_number, updated_at_utc
            FROM suppliers
            WHERE account_id = @account_id
            ORDER BY supplier_code;
            """;

        var suppliers = new List<Supplier>();
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            suppliers.Add(MapSupplier(reader));
        }

        return suppliers;
    }

    public async Task<Supplier?> GetByIdAsync(Guid accountId, Guid supplierId)
    {
        const string sql = """
            SELECT id, account_id, supplier_code, supplier_name, contact_name, phone_number, updated_at_utc
            FROM suppliers
            WHERE account_id = @account_id AND id = @supplier_id
            LIMIT 1;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        command.Parameters.AddWithValue("supplier_id", supplierId);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapSupplier(reader) : null;
    }

    public async Task AddAsync(Supplier supplier)
    {
        const string sql = """
            INSERT INTO suppliers (id, account_id, supplier_code, supplier_name, contact_name, phone_number, updated_at_utc)
            VALUES (@id, @account_id, @supplier_code, @supplier_name, @contact_name, @phone_number, @updated_at_utc);
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", supplier.Id);
        command.Parameters.AddWithValue("account_id", supplier.AccountId);
        command.Parameters.AddWithValue("supplier_code", supplier.SupplierCode);
        command.Parameters.AddWithValue("supplier_name", supplier.SupplierName);
        command.Parameters.AddWithValue("contact_name", supplier.ContactName);
        command.Parameters.AddWithValue("phone_number", supplier.PhoneNumber);
        command.Parameters.AddWithValue("updated_at_utc", supplier.UpdatedAtUtc);
        await command.ExecuteNonQueryAsync();
    }

    public async Task UpdateAsync(Supplier supplier)
    {
        const string sql = """
            UPDATE suppliers
            SET supplier_code = @supplier_code,
                supplier_name = @supplier_name,
                contact_name = @contact_name,
                phone_number = @phone_number,
                updated_at_utc = @updated_at_utc
            WHERE account_id = @account_id AND id = @id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", supplier.Id);
        command.Parameters.AddWithValue("account_id", supplier.AccountId);
        command.Parameters.AddWithValue("supplier_code", supplier.SupplierCode);
        command.Parameters.AddWithValue("supplier_name", supplier.SupplierName);
        command.Parameters.AddWithValue("contact_name", supplier.ContactName);
        command.Parameters.AddWithValue("phone_number", supplier.PhoneNumber);
        command.Parameters.AddWithValue("updated_at_utc", supplier.UpdatedAtUtc);
        await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(Guid accountId, Guid supplierId)
    {
        const string sql = """
            DELETE FROM suppliers
            WHERE account_id = @account_id AND id = @supplier_id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        command.Parameters.AddWithValue("supplier_id", supplierId);
        await command.ExecuteNonQueryAsync();
    }

    private static Supplier MapSupplier(NpgsqlDataReader reader)
    {
        return new Supplier
        {
            Id = reader.GetGuid("id"),
            AccountId = reader.GetGuid("account_id"),
            SupplierCode = reader.GetString("supplier_code"),
            SupplierName = reader.GetString("supplier_name"),
            ContactName = reader.GetString("contact_name"),
            PhoneNumber = reader.GetString("phone_number"),
            UpdatedAtUtc = reader.GetDateTime("updated_at_utc")
        };
    }
}
