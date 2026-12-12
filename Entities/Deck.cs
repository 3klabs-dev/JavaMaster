namespace JavaMaster.Api.Entities;

public class Deck
{
    public int Id { get; set; }

    public int OwnerUserId { get; set; }
    public User? Owner { get; set; }

    public string Name { get; set; } = "";
    public string? Description { get; set; }

    public int CoverNumber { get; set; }      // 1 to 6
    public int ItemCount { get; set; }        // 10, 15 or 20

    // JSON list of type ids, for example ["multiple-choice","fill-blank-code"]
    public string QuestionTypes { get; set; } = "[]";

    // "public" decks can be opened by anyone with the link; "private" only by the owner.
    public string Share { get; set; } = "public";

    // 6-character code a classmate can type on the Lobby to play this deck.
    // Only public decks can be found with it.
    public string ShareCode { get; set; } = "";

    // Archived decks are hidden from the Lobby and from other players, but the
    // owner can restore them or delete them permanently.
    public bool IsArchived { get; set; }

    // JSON array of the cards the builder saved, for example
    // [{"id":1,"type":"multiple-choice","question":"...","options":[...],"correct":0}]
    public string Cards { get; set; } = "[]";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}