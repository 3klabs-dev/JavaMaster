using System.Security.Claims;
using JavaMaster.Api.Constants;
using JavaMaster.Api.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace JavaMaster.Api.Services;

public interface IAuthCookieService
{
    Task SignInAsync(User user, bool persistent);
    Task SignOutAsync();
    Task<bool> WasPersistentAsync();
}

/// <summary>
/// Creates and clears the login cookie in one place, so a password change can
/// re-issue it for this browser while the rotated security stamp invalidates
/// every other cookie.
/// </summary>
public sealed class AuthCookieService : IAuthCookieService
{
    private readonly IHttpContextAccessor _http;

    public AuthCookieService(IHttpContextAccessor http) => _http = http;

    public static string NewSecurityStamp() => Guid.NewGuid().ToString("N");

    public async Task SignInAsync(User user, bool persistent)
    {
        var context = Context();

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username ?? user.FullName),
            new Claim(AuthClaimTypes.SecurityStamp, user.SecurityStamp ?? "")
        }, CookieAuthenticationDefaults.AuthenticationScheme);

        var properties = new AuthenticationProperties
        {
            IsPersistent = persistent,
            ExpiresUtc = DateTimeOffset.UtcNow.AddDays(persistent ? 7 : 1)
        };

        await context.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            properties);
    }

    public Task SignOutAsync() =>
        Context().SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

    public async Task<bool> WasPersistentAsync()
    {
        var result = await Context().AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return result.Properties?.IsPersistent ?? false;
    }

    private HttpContext Context() =>
        _http.HttpContext ?? throw new InvalidOperationException("No HTTP context is available.");
}
