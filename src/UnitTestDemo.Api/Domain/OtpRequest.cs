namespace UnitTestDemo.Api.Domain;

public sealed class OtpRequest
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public Guid UserId { get; set; }

    public string Code { get; set; } = string.Empty;

    public DateTime RequestedAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? ConsumedAtUtc { get; set; }

    public User? User { get; set; }
}
