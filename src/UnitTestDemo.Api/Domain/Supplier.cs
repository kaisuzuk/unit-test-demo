namespace UnitTestDemo.Api.Domain;

public sealed class Supplier
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public string SupplierCode { get; set; } = string.Empty;

    public string SupplierName { get; set; } = string.Empty;

    public string ContactName { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public DateTime UpdatedAtUtc { get; set; }
}
