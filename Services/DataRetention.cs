using JavaMaster.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace JavaMaster.Api.Services;

/// <summary>
/// Small housekeeping tasks that keep abandoned study sessions from growing
/// forever. Completed sessions are kept because they are part of the player's
/// deck history.
/// </summary>
public static class DataRetention
{
    private const int AbandonedSessionDays = 7;

    public static async Task CleanupAsync(AppDbContext db)
    {
        var cutoff = DateTime.UtcNow.AddDays(-AbandonedSessionDays);
        await db.DeckStudySessions
            .Where(s => s.CompletedAt == null && s.StartedAt < cutoff)
            .ExecuteDeleteAsync();

        // Question attempts are intentionally kept: they are learning history
        // and the lesson completion check only reads recent ones.
    }
}
