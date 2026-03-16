using Npgsql;
using UnitTestDemo.Api.Data;
using UnitTestDemo.Api.Domain;

namespace UnitTestDemo.Api.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ProductRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<List<Product>> GetActiveByAccountAsync(Guid accountId)
    {
        const string sql = """
            SELECT
                p.id, p.account_id, p.product_code, p.product_name, p.supplier_id, p.unit_price, p.is_active, p.updated_at_utc,
                s.id AS supplier_entity_id, s.supplier_code, s.supplier_name, s.contact_name, s.phone_number, s.updated_at_utc AS supplier_updated_at_utc
            FROM products p
            INNER JOIN suppliers s ON s.id = p.supplier_id
            WHERE p.account_id = @account_id
            ORDER BY p.product_code;
            """;

        return await QueryProductsAsync(sql, accountId, null);
    }

    public async Task<List<Product>> GetByIdsAsync(Guid accountId, IReadOnlyCollection<Guid> productIds)
    {
        if (productIds.Count == 0)
        {
            return new List<Product>();
        }

        const string sql = """
            SELECT
                p.id, p.account_id, p.product_code, p.product_name, p.supplier_id, p.unit_price, p.is_active, p.updated_at_utc,
                s.id AS supplier_entity_id, s.supplier_code, s.supplier_name, s.contact_name, s.phone_number, s.updated_at_utc AS supplier_updated_at_utc
            FROM products p
            INNER JOIN suppliers s ON s.id = p.supplier_id
            WHERE p.account_id = @account_id
              AND p.id = ANY(@product_ids);
            """;

        return await QueryProductsAsync(sql, accountId, productIds.ToArray());
    }

    public async Task<Product?> GetByIdAsync(Guid accountId, Guid productId)
    {
        var products = await GetByIdsAsync(accountId, new[] { productId });
        return products.SingleOrDefault();
    }

    public async Task AddAsync(Product product)
    {
        const string sql = """
            INSERT INTO products (id, account_id, product_code, product_name, supplier_id, unit_price, is_active, updated_at_utc)
            VALUES (@id, @account_id, @product_code, @product_name, @supplier_id, @unit_price, @is_active, @updated_at_utc);
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", product.Id);
        command.Parameters.AddWithValue("account_id", product.AccountId);
        command.Parameters.AddWithValue("product_code", product.ProductCode);
        command.Parameters.AddWithValue("product_name", product.ProductName);
        command.Parameters.AddWithValue("supplier_id", product.SupplierId);
        command.Parameters.AddWithValue("unit_price", product.UnitPrice);
        command.Parameters.AddWithValue("is_active", product.IsActive);
        command.Parameters.AddWithValue("updated_at_utc", product.UpdatedAtUtc);
        await command.ExecuteNonQueryAsync();
    }

    public async Task UpdateAsync(Product product)
    {
        const string sql = """
            UPDATE products
            SET product_code = @product_code,
                product_name = @product_name,
                supplier_id = @supplier_id,
                unit_price = @unit_price,
                is_active = @is_active,
                updated_at_utc = @updated_at_utc
            WHERE account_id = @account_id AND id = @id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", product.Id);
        command.Parameters.AddWithValue("account_id", product.AccountId);
        command.Parameters.AddWithValue("product_code", product.ProductCode);
        command.Parameters.AddWithValue("product_name", product.ProductName);
        command.Parameters.AddWithValue("supplier_id", product.SupplierId);
        command.Parameters.AddWithValue("unit_price", product.UnitPrice);
        command.Parameters.AddWithValue("is_active", product.IsActive);
        command.Parameters.AddWithValue("updated_at_utc", product.UpdatedAtUtc);
        await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(Guid accountId, Guid productId)
    {
        const string sql = """
            DELETE FROM products
            WHERE account_id = @account_id AND id = @product_id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        command.Parameters.AddWithValue("product_id", productId);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<List<Product>> QueryProductsAsync(string sql, Guid accountId, Guid[]? productIds)
    {
        var products = new List<Product>();
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        if (productIds is not null)
        {
            command.Parameters.AddWithValue("product_ids", productIds);
        }

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            products.Add(new Product
            {
                Id = reader.GetGuid("id"),
                AccountId = reader.GetGuid("account_id"),
                ProductCode = reader.GetString("product_code"),
                ProductName = reader.GetString("product_name"),
                SupplierId = reader.GetGuid("supplier_id"),
                UnitPrice = reader.GetDecimal("unit_price"),
                IsActive = reader.GetBoolean("is_active"),
                UpdatedAtUtc = reader.GetDateTime("updated_at_utc"),
                Supplier = new Supplier
                {
                    Id = reader.GetGuid("supplier_entity_id"),
                    AccountId = accountId,
                    SupplierCode = reader.GetString("supplier_code"),
                    SupplierName = reader.GetString("supplier_name"),
                    ContactName = reader.GetString("contact_name"),
                    PhoneNumber = reader.GetString("phone_number"),
                    UpdatedAtUtc = reader.GetDateTime("supplier_updated_at_utc")
                }
            });
        }

        return products;
    }
}
