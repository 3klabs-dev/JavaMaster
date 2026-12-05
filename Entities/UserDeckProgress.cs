namespace JavaMaster.Api.Entities;

/// <summary>
/// One player's results for one deck. A deck pays its XP and coins only the
/// first time it is passed, so replaying it cannot farm rewards.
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
}
