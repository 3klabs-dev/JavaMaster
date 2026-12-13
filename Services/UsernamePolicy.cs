using System.Text.RegularExpressions;

namespace JavaMaster.Api.Services;

/// <summary>
/// One place for the login-username rules, shared by signup and the Settings
/// username change so the two cannot drift.
/// </summary>
public static class UsernamePolicy
{
    public const int MinLength = 3;
    public const int MaxLength = 30;

    private static readonly Regex Pattern =
        new("^[a-zA-Z0-9._]{3,30}$", RegexOptions.Compiled);

    public static bool TryValidate(string? username, out string error)
    {
        var value = (username ?? "").Trim();
        if (value.Length < MinLength || value.Length > MaxLength || !Pattern.IsMatch(value))
        {
            error = "Username must be 3 to 30 letters, numbers, periods or underscores.";
            return false;
        }

        error = "";
        return true;
    }

    public static string Normalize(string username) => username.Trim().ToLowerInvariant();
}
