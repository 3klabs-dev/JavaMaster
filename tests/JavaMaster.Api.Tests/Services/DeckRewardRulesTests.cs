using JavaMaster.Api.Services;

namespace JavaMaster.Api.Tests.Services;

public class DeckRewardRulesTests
{
    [Theory]
    [InlineData(100, 100, 120, 30)]
    [InlineData(90, 100, 120, 30)]
    [InlineData(89, 75, 90, 22)]
    [InlineData(80, 75, 90, 22)]
    [InlineData(79, 50, 60, 15)]
    [InlineData(60, 50, 60, 15)]
    [InlineData(59, 0, 0, 0)]
    public void Reward_UsesTheAccuracyTier(int accuracy, int percent, int xp, int coins)
    {
        var reward = DeckRewardRules.For(accuracy);

        Assert.Equal(percent, reward.Percent);
        Assert.Equal(xp, reward.Xp);
        Assert.Equal(coins, reward.Coins);
    }
}
