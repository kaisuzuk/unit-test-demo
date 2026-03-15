namespace UnitTestDemo.Api.ViewModels.Requests;

public sealed class RequestOtpRequestViewModel
{
    public string Email { get; set; } = string.Empty;
}

public sealed class VerifyOtpRequestViewModel
{
    public string Email { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;
}
