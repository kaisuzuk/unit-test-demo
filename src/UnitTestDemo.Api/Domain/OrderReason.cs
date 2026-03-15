namespace UnitTestDemo.Api.Domain;

public sealed class OrderReason
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public string ReasonCode { get; set; } = string.Empty;

    public string ReasonName { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
