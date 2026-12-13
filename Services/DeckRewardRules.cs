namespace JavaMaster.Api.Services;

/// <summary>
/// Lifetime deck rewards. A first pass pays the tier; a better replay pays the
/// difference up to the full amount. There is no daily reset.
/// </summary>
public static class DeckRewardRules
{
    public static readonly (int MinAccuracy, int Percent)[] Tiers =
    {
        (90, 100),
        (80, 75),
        (60, 50)
    };

    public sealed record Reward(int Percent, int Xp, int Coins);

    public static Reward For(int accuracy)
    {
        accuracy = Math.Clamp(accuracy, 0, 100);
        foreach (var (min, percent) in Tiers)
        {
            if (accuracy < min) continue;
            return new Reward(
                percent,
                GameRules.DeckCompletionXp * percent / 100,
                GameRules.DeckCompletionCoins * percent / 100);
        }

        return new Reward(0, 0, 0);
    }
}
