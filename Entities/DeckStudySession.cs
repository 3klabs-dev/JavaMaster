namespace JavaMaster.Api.Entities;

/// <summary>
/// One play-through of a deck. The server keeps the first-try result of every
/// card here, so the final score and reward cannot be decided by the browser.
/// </summary>
public class DeckStudySession
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public int UserId { get; set; }
    public User? User { get; set; }

    public int DeckId { get; set; }
    public Deck? Deck { get; set; }

    // JSON map: card index -> { FirstTryCorrect, Attempts }
    public string AnswersJson { get; set; } = "{}";

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}
