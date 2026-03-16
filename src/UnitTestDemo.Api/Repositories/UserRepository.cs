using Npgsql;
using UnitTestDemo.Api.Data;
using UnitTestDemo.Api.Domain;

namespace UnitTestDemo.Api.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public UserRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<User?> FindByEmailAsync(string email)
    {
        const string sql = """
            SELECT id, account_id, email, display_name, is_active, updated_at_utc
            FROM users
            WHERE lower(email) = lower(@email)
            LIMIT 1;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("email", email);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapUser(reader) : null;
    }

    public async Task<User?> GetByIdAsync(Guid accountId, Guid userId)
    {
        const string sql = """
            SELECT id, account_id, email, display_name, is_active, updated_at_utc
            FROM users
            WHERE account_id = @account_id AND id = @user_id
            LIMIT 1;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("account_id", accountId);
        command.Parameters.AddWithValue("user_id", userId);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapUser(reader) : null;
    }

    private static User MapUser(NpgsqlDataReader reader)
    {
        return new User
        {
            Id = reader.GetGuid("id"),
            AccountId = reader.GetGuid("account_id"),
            Email = reader.GetString("email"),
            DisplayName = reader.GetString("display_name"),
            IsActive = reader.GetBoolean("is_active"),
            UpdatedAtUtc = reader.GetDateTime("updated_at_utc")
        };
    }
}
