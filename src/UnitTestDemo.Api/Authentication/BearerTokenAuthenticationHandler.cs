using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace UnitTestDemo.Api.Authentication;

public sealed class BearerTokenAuthenticationHandler : AuthenticationHandler<BearerTokenAuthenticationOptions>
{
    private readonly IAccessTokenProtector _accessTokenProtector;

    public BearerTokenAuthenticationHandler(
        IOptionsMonitor<BearerTokenAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IAccessTokenProtector accessTokenProtector)
        : base(options, logger, encoder)
    {
        _accessTokenProtector = accessTokenProtector;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var token = Request.Headers.Authorization.ToString()["Bearer ".Length..].Trim();
        if (!_accessTokenProtector.TryUnprotect(token, out var payload) || payload is null)
        {
            return Task.FromResult(AuthenticateResult.Fail("The access token is invalid."));
        }

        if (payload.ExpiresAtUtc <= DateTime.UtcNow)
        {
            return Task.FromResult(AuthenticateResult.Fail("The access token is expired."));
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, payload.UserId.ToString()),
            new Claim(ClaimTypes.Email, payload.Email),
            new Claim("account_id", payload.AccountId.ToString())
        };

        var identity = new ClaimsIdentity(claims, BearerTokenAuthenticationDefaults.SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, BearerTokenAuthenticationDefaults.SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
