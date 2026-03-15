using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;

namespace UnitTestDemo.Api.Authentication;

public sealed class AccessTokenProtector : IAccessTokenProtector
{
    private readonly IDataProtector _protector;

    public AccessTokenProtector(IDataProtectionProvider dataProtectionProvider)
    {
        _protector = dataProtectionProvider.CreateProtector("UnitTestDemo.Api.AccessTokens");
    }

    public string Protect(AccessTokenPayload payload)
    {
        var json = JsonSerializer.Serialize(payload);
        var protectedBytes = _protector.Protect(Encoding.UTF8.GetBytes(json));
        return WebEncoders.Base64UrlEncode(protectedBytes);
    }

    public bool TryUnprotect(string token, out AccessTokenPayload? payload)
    {
        payload = null;

        try
        {
            var protectedBytes = WebEncoders.Base64UrlDecode(token);
            var json = Encoding.UTF8.GetString(_protector.Unprotect(protectedBytes));
            payload = JsonSerializer.Deserialize<AccessTokenPayload>(json);
            return payload is not null;
        }
        catch
        {
            return false;
        }
    }
}
