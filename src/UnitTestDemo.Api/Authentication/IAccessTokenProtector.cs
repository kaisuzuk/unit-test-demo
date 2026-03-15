namespace UnitTestDemo.Api.Authentication;

public interface IAccessTokenProtector
{
    string Protect(AccessTokenPayload payload);

    bool TryUnprotect(string token, out AccessTokenPayload? payload);
}
