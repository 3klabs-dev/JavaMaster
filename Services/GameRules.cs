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
    public const int DeckNameMaxLength = 40;
    public const int DeckDescriptionMaxLength = 200;
    public const int DeckCoverCount = 6;
    public static readonly int[] DeckItemOptions = { 10, 15, 20 };
    public static readonly string[] DeckQuestionTypes =
    {
        "multiple-choice", "true-false", "matching",
        "fill-blank-code", "drag-drop-code"
    };

    // A deck built in the deck builder is stored as one JSON array of cards.
    public const int DeckCardMaxCount = 100;
    public const int DeckCardsMaxJsonLength = 200_000;

    // Sharing and playing a deck.
    public const int DeckShareCodeLength = 6;
    public const int DeckPassAccuracy = 60;
    public const int DeckCompletionXp = 120;
    public const int DeckCompletionCoins = 30;
    public const int DeckRefillCost = 3;
    public const int DeckMaxHintsPerQuestion = 2;
}