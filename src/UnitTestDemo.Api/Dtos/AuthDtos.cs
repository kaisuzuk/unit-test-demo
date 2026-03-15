namespace UnitTestDemo.Api.Dtos;

public sealed class RequestOtpRequest
{
    public string Email { get; set; } = string.Empty;
}

public sealed class RequestOtpResponse
{
    public Guid OtpRequestId { get; set; }

    public string Email { get; set; } = string.Empty;

    public string DevOtpCode { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }
}

public sealed class VerifyOtpRequest
{
    public string Email { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;
}

public sealed class VerifyOtpResponse
{
    public string AccessToken { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public Guid UserId { get; set; }

    public Guid AccountId { get; set; }

    public string Email { get; set; } = string.Empty;
}
