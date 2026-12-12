using JavaMaster.Api.Services;

namespace JavaMaster.Api.Tests.Services;

public class CodeSubmissionLimiterTests
{
    [Fact]
    public void AllowsTenRunsPerPlayer_ThenBlocksTheEleventh()
    {
        var limiter = new CodeSubmissionLimiter();
        const int userId = 7;

        for (var i = 0; i < 10; i++)
            Assert.True(limiter.TryAcquire(userId), $"run {i + 1} should be allowed");

        Assert.False(limiter.TryAcquire(userId));
    }

    [Fact]
    public void OnePlayerHittingTheLimit_DoesNotBlockAnotherPlayer()
    {
        var limiter = new CodeSubmissionLimiter();

        for (var i = 0; i < 10; i++)
            Assert.True(limiter.TryAcquire(1));

        Assert.False(limiter.TryAcquire(1));
        Assert.True(limiter.TryAcquire(2));
    }
}
