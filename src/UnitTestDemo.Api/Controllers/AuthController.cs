using Microsoft.AspNetCore.Mvc;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Services;

namespace UnitTestDemo.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("request-otp")]
    public async Task<ActionResult<RequestOtpResponse>> RequestOtp([FromBody] RequestOtpRequest request)
    {
        return Ok(await _authService.RequestOtpAsync(request));
    }

    [HttpPost("verify-otp")]
    public async Task<ActionResult<VerifyOtpResponse>> VerifyOtp([FromBody] VerifyOtpRequest request)
    {
        return Ok(await _authService.VerifyOtpAsync(request));
    }
}
