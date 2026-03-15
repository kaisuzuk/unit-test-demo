namespace UnitTestDemo.Api.Authentication;

public sealed class AccessTokenPayload
{
    public Guid UserId { get; init; }

    public Guid AccountId { get; init; }

    public string Email { get; init; } = string.Empty;

    public DateTime ExpiresAtUtc { get; init; }
}
