namespace JavaMaster.Api.Entities;

/// <summary>
/// One player's results and lifetime reward for one deck. A better replay tops
/// up the difference until the full reward is paid, then stops.
/// </summary>
public class UserDeckProgress
{
    public int UserId { get; set; }
    public User? User { get; set; }

    public int DeckId { get; set; }
    public Deck? Deck { get; set; }

    public int TimesCompleted { get; set; }
    public int BestAccuracy { get; set; }
    public DateTime LastPlayedAt { get; set; } = DateTime.UtcNow;

    // Lifetime reward paid for this deck. The full amount is 120 XP / 30 coins.
    public int PaidXp { get; set; }
    public int PaidCoins { get; set; }

    // When the best accuracy was first reached. Used for leaderboard ties.
    public DateTime? BestAchievedAt { get; set; }
}
