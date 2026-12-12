using System.Text.RegularExpressions;
using JavaMaster.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace JavaMaster.Api.Tests.Services;

public class ErrorRuleSeedTests
{
    [Fact]
    public void Seed_HasFifteenActiveOrderedRules()
    {
        var rules = ErrorRuleSeed.All;

        Assert.Equal(15, rules.Length);
        Assert.Equal(Enumerable.Range(1, 15), rules.Select(r => r.Id));
        Assert.Equal(Enumerable.Range(1, 15), rules.Select(r => r.SortOrder));
        Assert.Equal(15, rules.Select(r => r.Pattern).Distinct().Count());

        Assert.All(rules, rule =>
        {
            Assert.True(rule.IsActive);
            Assert.False(string.IsNullOrWhiteSpace(rule.Pattern));
            Assert.False(string.IsNullOrWhiteSpace(rule.Message));
            Assert.False(string.IsNullOrWhiteSpace(rule.Help));
            Assert.True(rule.Pattern.Length <= 300);
            Assert.True(rule.Message.Length <= 300);
            Assert.True(rule.Help.Length <= 300);
            _ = new Regex(rule.Pattern);          // a bad pattern must fail here, not at runtime
        });
    }

    [Fact]
    public async Task Model_SeedsTheRules()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("ErrorRules-" + Guid.NewGuid())
            .Options;

        using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        Assert.Equal(15, await db.ErrorRules.CountAsync());
        Assert.Equal(15, await db.ErrorRules.CountAsync(r => r.IsActive));
    }
}
