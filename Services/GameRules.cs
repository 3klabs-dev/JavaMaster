namespace JavaMaster.Api.Services;

public static class GameRules
{
    public const int StartingCoins = 80;
    public const int MaxItemStack = 30;

    public const int StreakBonusCoins = 30;
    public const int DailyXp = 10;
    public const int DailyCoins = 5;

    public static readonly (string Code, int Qty)[] StartingItems =
    {
        ("HEAL_POTION", 3),
        ("HINT", 3),
        ("STREAK_REPAIR", 1)
    };

    // Decks
    public const int DeckNameMaxLength = 30;
    // The database column stays wider than the product limit so existing rows
    // are not truncated; the API still rejects names longer than 30.
    public const int DeckNameColumnMaxLength = 40;
    public const int DeckDescriptionMaxLength = 200;
    public const int DeckCoverCount = 6;
    public static readonly int[] DeckItemOptions = { 10, 15, 20 };
    public static readonly string[] DeckQuestionTypes =
    {
        "multiple-choice", "true-false", "matching",
        "fill-blank-code", "drag-drop-code"
    };

    // A deck built in the deck builder is stored as one JSON array of cards.
    public const int DeckMinCards = 1;
    public const int DeckMinCardsForReward = 5;
    public const int DeckMinTypesForReward = 2;
    public const int DeckCardMaxCount = 35;
    public const int DeckCardsMaxJsonLength = 200_000;

    // Per-card limits. These are checked on the server, never trusted from
    // the browser, so a malformed deck cannot be stored.
    public const int DeckQuestionMaxLength = 200;
    public const int DeckOptionMaxLength = 60;       // multiple-choice options
    public const int DeckMatchTextMaxLength = 40;    // matching item and answer
    public const int DeckMinPairs = 2;
    public const int DeckMaxPairs = 8;
    public const int DeckCodeMaxLength = 1000;
    public const int DeckMinBlanks = 1;
    public const int DeckMaxBlanks = 5;
    public const int DeckAnswerMaxLength = 40;       // blank answers and decoys
    public const int DeckMaxDecoys = 5;

    public static readonly string[] DeckShareValues = { "public", "private" };

    // Sharing and playing a deck.
    public const int DeckShareCodeLength = 6;
    public const int DeckPassAccuracy = 60;
    public const int DeckFailAccuracy = 40;   // below this a run counts as failed
    public const int DeckCompletionXp = 120;
    public const int DeckCompletionCoins = 30;
    public const int DeckRefillCost = 3;
    public const int DeckMaxHintsPerQuestion = 2;
}