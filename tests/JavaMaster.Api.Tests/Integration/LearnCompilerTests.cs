using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace JavaMaster.Api.Tests.Integration;

public class LearnCompilerTests
{
    [Fact]
    public async Task Practice_WrongAnswer_FallsBackToTheExplanation_WhenCompilerIsOff()
    {
        using var factory = new ApiFactory();
        await factory.SeedAsync();
        using var client = await factory.CreateSignedInClientAsync();

        var response = await client.PostAsJsonAsync(
            $"/api/learn/questions/{factory.PracticeQuestionId}/check", new
            {
                nodeId = factory.PracticeNodeId,
                answer = new
                {
                    text = "wrong",
                    code = "class Main { public static void main(String[] args) { } }"
                }
            });

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(body.GetProperty("correct").GetBoolean());
        Assert.Equal("The practice explanation.", body.GetProperty("message").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("error").ValueKind);
    }

    [Fact]
    public async Task Practice_WhenCompilerIsEnabledButJdkIsMissing_ReturnsAFriendlyError()
    {
        using var factory = new ApiFactory(compilerEnabled: true, javaBinPath: "Z:\\missing-jdk");
        await factory.SeedAsync();
        using var client = await factory.CreateSignedInClientAsync();

        var response = await client.PostAsJsonAsync(
            $"/api/learn/questions/{factory.PracticeQuestionId}/check", new
            {
                nodeId = factory.PracticeNodeId,
                answer = new
                {
                    text = "wrong",
                    code = "class Main { public static void main(String[] args) { } }"
                }
            });

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.GetProperty("correct").GetBoolean());
        Assert.Contains("not installed", body.GetProperty("error").GetString());
        Assert.Contains("Ask your teacher", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task FinalTest_WhenCompilerIsDisabled_ReturnsAClearMessage()
    {
        using var factory = new ApiFactory();
        await factory.SeedAsync();
        using var client = await factory.CreateSignedInClientAsync();

        var response = await client.PostAsJsonAsync(
            $"/api/learn/questions/{factory.ProjectQuestionId}/check", new
            {
                nodeId = factory.ProjectNodeId,
                answer = new { code = "class Main { }" }
            });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("turned off for this demo", body.GetProperty("error").GetString());
    }

    [Fact]
    public async Task FinalTest_WhenCompilerIsEnabledButJdkIsMissing_ReturnsAClearMessage()
    {
        using var factory = new ApiFactory(compilerEnabled: true, javaBinPath: "Z:\\missing-jdk");
        await factory.SeedAsync();
        using var client = await factory.CreateSignedInClientAsync();

        var response = await client.PostAsJsonAsync(
            $"/api/learn/questions/{factory.ProjectQuestionId}/check", new
            {
                nodeId = factory.ProjectNodeId,
                answer = new { code = "class Main { }" }
            });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("not installed", body.GetProperty("error").GetString());
    }
}
