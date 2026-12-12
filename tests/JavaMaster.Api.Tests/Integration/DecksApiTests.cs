using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace JavaMaster.Api.Tests.Integration;

public class DecksApiTests : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private readonly ApiFactory _factory;
    private HttpClient _client = null!;

    public DecksApiTests(ApiFactory factory) => _factory = factory;

    public async Task InitializeAsync()
    {
        await _factory.SeedAsync();
        _client = await _factory.CreateSignedInClientAsync();
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ShopPurchase_CreatesAndClearsANotification()
    {
        using var factory = new ApiFactory();
        await factory.SeedAsync();
        using var client = await factory.CreateSignedInClientAsync();

        var buy = await client.PostAsJsonAsync("/api/shop/buy", new { code = "HINT", packSize = 5 });
        buy.EnsureSuccessStatusCode();

        var list = await client.GetFromJsonAsync<JsonElement>("/api/notifications");
        Assert.Equal(1, list.GetProperty("unread").GetInt32());

        var notifications = list.GetProperty("notifications");
        Assert.Equal(1, notifications.GetArrayLength());
        Assert.Contains("bought", notifications[0].GetProperty("message").GetString());

        var read = await client.PostAsync("/api/notifications/read", null);
        read.EnsureSuccessStatusCode();

        var afterRead = await client.GetFromJsonAsync<JsonElement>("/api/notifications");
        Assert.Equal(0, afterRead.GetProperty("unread").GetInt32());

        var clear = await client.DeleteAsync("/api/notifications");
        Assert.Equal(HttpStatusCode.NoContent, clear.StatusCode);
    }

    [Fact]
    public async Task PrivateDeck_IsHiddenFromAnotherPlayer()
    {
        var get = await _client.GetAsync($"/api/decks/{_factory.PrivateDeckId}");
        var study = await _client.GetAsync($"/api/decks/{_factory.PrivateDeckId}/study");

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, study.StatusCode);
    }

    [Fact]
    public async Task Study_DoesNotSendAnswerKeys()
    {
        var response = await _client.GetAsync($"/api/decks/{_factory.PublicDeckId}/study");
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("\"correct\"", json);
        Assert.DoesNotContain("\"answers\"", json);
        Assert.DoesNotContain("\"answer\"", json);
    }

    [Fact]
    public async Task Check_IsGradedByTheServer()
    {
        var study = await StartStudyAsync();

        var correct = await CheckAsync(study.SessionId, selected: 1);
        var wrong = await CheckAsync(study.SessionId, selected: 0);

        Assert.True(correct);
        Assert.False(wrong);
    }

    [Fact]
    public async Task Hint_NamesAWrongOption()
    {
        var study = await StartStudyAsync();

        var response = await _client.PostAsJsonAsync($"/api/decks/{_factory.PublicDeckId}/hint", new
        {
            sessionId = study.SessionId,
            cardIndex = 0,
            exclude = Array.Empty<int>()
        });
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var index = body.GetProperty("index").GetInt32();

        Assert.NotEqual(1, index);   // 1 is the correct option
        Assert.True(body.GetProperty("quantity").GetInt32() < 10);   // one hint was spent
    }

    [Fact]
    public async Task Leaderboard_ShowsTheBestPassedRun_WithRankAndIcon()
    {
        var study = await StartStudyAsync();
        Assert.True(await CheckAsync(study.SessionId, selected: 1));

        var complete = await _client.PostAsJsonAsync(
            $"/api/decks/{_factory.PublicDeckId}/complete",
            new { sessionId = study.SessionId });
        complete.EnsureSuccessStatusCode();

        var board = await _client.GetFromJsonAsync<JsonElement>(
            $"/api/decks/{_factory.PublicDeckId}/leaderboard");

        var entries = board.GetProperty("entries");
        Assert.True(entries.GetArrayLength() >= 1);

        var me = entries.EnumerateArray().First(e => e.GetProperty("isYou").GetBoolean());
        Assert.Equal(100, me.GetProperty("accuracy").GetInt32());
        Assert.False(string.IsNullOrEmpty(me.GetProperty("rankName").GetString()));
        Assert.StartsWith("/rank titles/", me.GetProperty("rankIcon").GetString());
    }

    [Fact]
    public async Task Leaderboard_ForAPrivateDeck_IsHiddenFromAnotherPlayer()
    {
        var response = await _client.GetAsync($"/api/decks/{_factory.PrivateDeckId}/leaderboard");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<(Guid SessionId, JsonElement Body)> StartStudyAsync()
    {
        var response = await _client.GetAsync($"/api/decks/{_factory.PublicDeckId}/study");
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (body.GetProperty("sessionId").GetGuid(), body);
    }

    private async Task<bool> CheckAsync(Guid sessionId, int selected)
    {
        var response = await _client.PostAsJsonAsync($"/api/decks/{_factory.PublicDeckId}/check", new
        {
            sessionId,
            cardIndex = 0,
            answer = new { selected }
        });
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("correct").GetBoolean();
    }
}
