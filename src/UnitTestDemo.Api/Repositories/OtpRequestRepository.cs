using Npgsql;
using UnitTestDemo.Api.Data;
using UnitTestDemo.Api.Domain;

namespace UnitTestDemo.Api.Repositories;

public sealed class OtpRequestRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public OtpRequestRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task AddAsync(OtpRequest otpRequest)
    {
        const string sql = """
            INSERT INTO otp_requests (id, account_id, user_id, code, requested_at_utc, expires_at_utc, consumed_at_utc)
            VALUES (@id, @account_id, @user_id, @code, @requested_at_utc, @expires_at_utc, @consumed_at_utc);
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", otpRequest.Id);
        command.Parameters.AddWithValue("account_id", otpRequest.AccountId);
        command.Parameters.AddWithValue("user_id", otpRequest.UserId);
        command.Parameters.AddWithValue("code", otpRequest.Code);
        command.Parameters.AddWithValue("requested_at_utc", otpRequest.RequestedAtUtc);
        command.Parameters.AddWithValue("expires_at_utc", otpRequest.ExpiresAtUtc);
        command.Parameters.AddWithValue("consumed_at_utc", (object?)otpRequest.ConsumedAtUtc ?? DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<OtpRequest?> GetLatestActiveAsync(Guid userId, string code)
    {
        const string sql = """
            SELECT id, account_id, user_id, code, requested_at_utc, expires_at_utc, consumed_at_utc
            FROM otp_requests
            WHERE user_id = @user_id
              AND code = @code
              AND consumed_at_utc IS NULL
            ORDER BY requested_at_utc DESC
            LIMIT 1;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("user_id", userId);
        command.Parameters.AddWithValue("code", code);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new OtpRequest
            {
                Id = reader.GetGuid("id"),
                AccountId = reader.GetGuid("account_id"),
                UserId = reader.GetGuid("user_id"),
                Code = reader.GetString("code"),
                RequestedAtUtc = reader.GetDateTime("requested_at_utc"),
                ExpiresAtUtc = reader.GetDateTime("expires_at_utc"),
                ConsumedAtUtc = reader.GetNullableDateTime("consumed_at_utc")
            }
            : null;
    }

    public async Task MarkConsumedAsync(Guid otpRequestId, DateTime consumedAtUtc)
    {
        const string sql = """
            UPDATE otp_requests
            SET consumed_at_utc = @consumed_at_utc
            WHERE id = @id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("consumed_at_utc", consumedAtUtc);
        command.Parameters.AddWithValue("id", otpRequestId);
        await command.ExecuteNonQueryAsync();
    }
}
