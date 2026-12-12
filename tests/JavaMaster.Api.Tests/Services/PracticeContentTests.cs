using JavaMaster.Api.Data;

namespace JavaMaster.Api.Tests.Services;

public class PracticeContentTests
{
    [Fact]
    public void Practices_HaveFiveQuestionsEach_AndUniqueCodes()
    {
        var practices = PracticeContent.Practices;

        Assert.Equal(2, practices.Length);
        Assert.All(practices, p => Assert.Equal(5, p.Questions.Length));

        var codes = practices.SelectMany(p => p.Questions).Select(q => q.Code).ToList();
        Assert.Equal(codes.Count, codes.Distinct().Count());
    }

    [Fact]
    public void JavaBasics2_IsTheSecondPracticeNode()
    {
        var practice = Assert.Single(PracticeContent.Practices, p => p.NodeOrder == 6);

        Assert.Equal("Java Basics 2", practice.NodeTitle);
        Assert.Equal(5, practice.Questions.Length);
        Assert.All(practice.Questions, q => Assert.StartsWith("java-basics-2-", q.Code));
    }
}
