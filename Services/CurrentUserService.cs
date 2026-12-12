using System.Security.Claims;
using JavaMaster.Api.Constants;
using JavaMaster.Api.Data;
using JavaMaster.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JavaMaster.Api.Services;

public interface ICurrentUserService
{
    Task<User> GetAsync();
}

// The user comes from the login cookie. No cookie (or a deleted account, or a
// cookie issued before the last password change) means the request is not
// signed in, and the API answers 401.
public class CurrentUserService : ICurrentUserService
{
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _http;

    public CurrentUserService(AppDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    public async Task<User> GetAsync()
    {
        var principal = _http.HttpContext?.User;
        var idText = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idText, out var id))
            throw new UnauthorizedAccessException();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
        if (user == null)
            throw new UnauthorizedAccessException();

        // A password change or account deletion rotates the stamp, so any other
        // browser still holding the old cookie is signed out here.
        if (!string.IsNullOrEmpty(user.SecurityStamp))
        {
            var stamp = principal?.FindFirstValue(AuthClaimTypes.SecurityStamp);
            if (stamp != user.SecurityStamp)
                throw new UnauthorizedAccessException();
        }

        return user;
    }
}
