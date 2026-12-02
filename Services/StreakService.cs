using JavaMaster.Api.Entities;

namespace JavaMaster.Api.Services;

public static class StreakService
{
    private static TimeZoneInfo _timeZone = FindDefaultTimeZone();

    // Called once at startup. "Asia/Manila" is the default for new installs.
    public static void Configure(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            _timeZone = FindDefaultTimeZone();
            return;
        }

        try
        {
            _timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            _timeZone = FindDefaultTimeZone();
        }
        catch (InvalidTimeZoneException)
        {
            _timeZone = FindDefaultTimeZone();
        }
    }

    public static DateOnly Today() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _timeZone));

    public static DateTime NextMidnightUtc(DateOnly today)
    {
        var localMidnight = DateTime.SpecifyKind(
            today.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(localMidnight, _timeZone);
    }

    // Counts today as an active day and returns the streak bonus coins,
    // or 0 if today was already counted. The caller saves the changes.
    public static int RecordActivity(User user)
    {
        var today = Today();
        if (user.LastActivityDate == today) return 0;

        user.CurrentStreak = user.LastActivityDate == today.AddDays(-1) ? user.CurrentStreak + 1 : 1;
        user.LongestStreak = Math.Max(user.LongestStreak, user.CurrentStreak);
        user.LastActivityDate = today;
        user.Coins += GameRules.StreakBonusCoins;
        return GameRules.StreakBonusCoins;
    }

    private static TimeZoneInfo FindDefaultTimeZone()
    {
        // Windows may use the older id, while other systems use the IANA id.
        foreach (var id in new[] { "Asia/Manila", "Singapore Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }

        return TimeZoneInfo.CreateCustomTimeZone(
            "UTC+8", TimeSpan.FromHours(8), "UTC+8", "UTC+8");
    }
}
