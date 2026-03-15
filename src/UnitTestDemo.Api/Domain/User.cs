namespace UnitTestDemo.Api.Domain;

public sealed class User
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public string Email { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public Account? Account { get; set; }
}
