using System.Security.Cryptography;
using UnitTestDemo.Api.Authentication;
using UnitTestDemo.Api.Domain;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Repositories;
using UnitTestDemo.Api.ViewModels.Requests;

namespace UnitTestDemo.Api.Services;

public sealed class AuthService
{
    private readonly IConfiguration _configuration;
    private readonly IAccessTokenProtector _accessTokenProtector;
    private readonly UserRepository _userRepository;
    private readonly OtpRequestRepository _otpRequestRepository;

    public AuthService(
        IConfiguration configuration,
        IAccessTokenProtector accessTokenProtector,
        UserRepository userRepository,
        OtpRequestRepository otpRequestRepository)
    {
        _configuration = configuration;
        _accessTokenProtector = accessTokenProtector;
        _userRepository = userRepository;
        _otpRequestRepository = otpRequestRepository;
    }

    public async Task<RequestOtpResponse> RequestOtpAsync(RequestOtpRequestViewModel request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalizedEmail))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Email is required.");
        }

        var user = await _userRepository.FindByEmailAsync(normalizedEmail);
        if (user is null || !user.IsActive)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Active user not found for the supplied email.");
        }

        var otpRequest = new OtpRequest
        {
            Id = Guid.NewGuid(),
            AccountId = user.AccountId,
            UserId = user.Id,
            Code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6"),
            RequestedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5)
        };

        await _otpRequestRepository.AddAsync(otpRequest);

        return new RequestOtpResponse
        {
            OtpRequestId = otpRequest.Id,
            Email = user.Email,
            DevOtpCode = otpRequest.Code,
            ExpiresAtUtc = otpRequest.ExpiresAtUtc
        };
    }

    public async Task<VerifyOtpResponse> VerifyOtpAsync(VerifyOtpRequestViewModel request)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalizedEmail) || string.IsNullOrWhiteSpace(request.Code))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "Email and code are required.");
        }

        var user = await _userRepository.FindByEmailAsync(normalizedEmail);
        if (user is null || !user.IsActive)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "Active user not found for the supplied email.");
        }

        var otpRequest = await _otpRequestRepository.GetLatestActiveAsync(user.Id, request.Code.Trim());
        if (otpRequest is null)
        {
            throw new ApiException(StatusCodes.Status401Unauthorized, "OTP code is invalid.");
        }

        if (otpRequest.ExpiresAtUtc <= DateTime.UtcNow)
        {
            throw new ApiException(StatusCodes.Status401Unauthorized, "OTP code is expired.");
        }

        await _otpRequestRepository.MarkConsumedAsync(otpRequest.Id, DateTime.UtcNow);

        var lifetimeMinutes = _configuration.GetValue<int?>("AccessToken:LifetimeMinutes") ?? 480;
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(lifetimeMinutes);

        var token = _accessTokenProtector.Protect(new AccessTokenPayload
        {
            UserId = user.Id,
            AccountId = user.AccountId,
            Email = user.Email,
            ExpiresAtUtc = expiresAtUtc
        });

        return new VerifyOtpResponse
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            UserId = user.Id,
            AccountId = user.AccountId,
            Email = user.Email
        };
    }
}
