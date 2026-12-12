using System.Text.RegularExpressions;
using JavaMaster.Api.Constants;
using JavaMaster.Api.Data;
using JavaMaster.Api.Entities;
using JavaMaster.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace JavaMaster.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private static readonly Regex UsernamePattern =
        new("^[a-zA-Z0-9._]{3,30}$", RegexOptions.Compiled);

    private readonly AppDbContext _db;
    private readonly LoginThrottle _throttle;
    private readonly IAuthCookieService _auth;
    private readonly PasswordHasher<User> _hasher = new();

    public AuthController(AppDbContext db, LoginThrottle throttle, IAuthCookieService auth)
    {
        _db = db;
        _throttle = throttle;
        _auth = auth;
    }

    public record SignupRequest(string? Username, string? Password);
    public record LoginRequest(string? Username, string? Password, bool? Remember);

    [HttpPost("signup")]
    [EnableRateLimiting(AuthPolicies.Auth)]
    public async Task<IActionResult> Signup([FromBody] SignupRequest? req)
    {
        var username = (req?.Username ?? "").Trim();
        var password = req?.Password ?? "";

        if (!UsernamePattern.IsMatch(username))
            return BadRequest(new { error = "Username must be 3 to 30 letters, numbers, periods or underscores." });
        if (!PasswordPolicy.TryValidate(password, out var passwordError))
            return BadRequest(new { error = passwordError });

        var normalized = username.ToLowerInvariant();
        var taken = await _db.Users.AnyAsync(u =>
            u.Username != null && u.Username.ToLower() == normalized);
        if (taken)
            return Conflict(new { error = "That username is already taken." });

        var user = new User
        {
            Username = username,
            FullName = username,
            MicrosoftObjectId = "local:" + normalized,
            Email = normalized + "@javamaster.local",
            SecurityStamp = AuthCookieService.NewSecurityStamp(),
            Coins = GameRules.StartingCoins
        };
        user.PasswordHash = _hasher.HashPassword(user, password);

        _db.Users.Add(user);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Two sign-ups can race for the same username. The unique index lets
            // only one win, and the other is told the name is taken.
            return Conflict(new { error = "That username is already taken." });
        }

        await StartingKit.GiveAsync(_db, user);
        await _auth.SignInAsync(user, persistent: false);

        return Ok(new { user = Profile(user) });
    }

    [HttpPost("login")]
    [EnableRateLimiting(AuthPolicies.Auth)]
    public async Task<IActionResult> Login([FromBody] LoginRequest? req)
    {
        var username = (req?.Username ?? "").Trim();
        var password = req?.Password ?? "";
        var key = username.ToLowerInvariant();

        // A locked username is refused before the password is even checked.
        if (key.Length > 0 && _throttle.IsLocked(key))
            return StatusCode(StatusCodes.Status429TooManyRequests, new
            {
                error = "Too many failed attempts. Please wait 15 minutes and try again."
            });

        var user = await _db.Users.FirstOrDefaultAsync(u =>
            u.Username != null && u.Username.ToLower() == key && !u.IsDeleted);

        var ok = user != null
                 && user.PasswordHash != null
                 && _hasher.VerifyHashedPassword(user, user.PasswordHash, password)
                    != PasswordVerificationResult.Failed;

        if (!ok)
        {
            if (key.Length > 0) _throttle.RecordFailure(key);
            return Unauthorized(new { error = "Invalid username or password." });
        }

        _throttle.Reset(key);

        var needsSave = false;

        // A password hash created with older settings is upgraded on the next
        // successful login, so the stored hash gets stronger over time.
        if (_hasher.VerifyHashedPassword(user!, user!.PasswordHash!, password)
            == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _hasher.HashPassword(user, password);
            needsSave = true;
        }

        // Accounts created before the stamp existed get one on first login.
        if (string.IsNullOrEmpty(user.SecurityStamp))
        {
            user.SecurityStamp = AuthCookieService.NewSecurityStamp();
            needsSave = true;
        }

        if (needsSave) await _db.SaveChangesAsync();

        await _auth.SignInAsync(user!, req?.Remember == true);

        return Ok(new { user = Profile(user!) });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _auth.SignOutAsync();
        return Ok();
    }

    // The sign-up checklist can read the rules instead of hardcoding them.
    [HttpGet("password-policy")]
    public IActionResult GetPasswordPolicy() => Ok(PasswordPolicy.Describe());

    private static object Profile(User user) => new
    {
        username = user.Username,
        fullName = user.FullName,
        email = user.Email,
        coins = user.Coins,
        onboarded = user.OnboardedAt != null
    };
}
