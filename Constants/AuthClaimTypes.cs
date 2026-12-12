namespace JavaMaster.Api.Constants;

public static class AuthClaimTypes
{
    /// <summary>
    /// Rotated whenever the password changes. A cookie with an old stamp no
    /// longer matches the user row, so every other device is signed out.
    /// </summary>
    public const string SecurityStamp = "jm:stamp";
}
