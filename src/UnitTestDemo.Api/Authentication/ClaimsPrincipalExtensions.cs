using System.Security.Claims;

namespace UnitTestDemo.Api.Authentication;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new ApiException(StatusCodes.Status401Unauthorized, "Missing user_id claim.");
    }

    public static Guid GetAccountId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue("account_id");
        return Guid.TryParse(value, out var accountId)
            ? accountId
            : throw new ApiException(StatusCodes.Status401Unauthorized, "Missing account_id claim.");
    }
}
