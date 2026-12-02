using System.Text.Json;
using JavaMaster.Api.Services;

namespace JavaMaster.Api.Tests.Services;

public class DeckStudyTests
{
    private static JsonElement J(string json) => JsonSerializer.Deserialize<JsonElement>(json);

    private static JsonElement Card(string json) => J(json);

    [Fact]
    public void MultipleChoice_ComparesTheSelectedIndex()
    {
        var card = Card("""
            {"type":"multiple-choice","question":"Pick","options":["A","B","C","D"],"correct":1}
            """);

        Assert.True(DeckStudy.IsCorrect(card, J("""{"selected":1}""")));
        Assert.False(DeckStudy.IsCorrect(card, J("""{"selected":0}""")));
    }

    [Fact]
    public void TrueFalse_ComparesTheSelectedIndex()
    {
        var card = Card("""{"type":"true-false","question":"True?","answer":true}""");

        Assert.True(DeckStudy.IsCorrect(card, J("""{"selected":0}""")));
        Assert.False(DeckStudy.IsCorrect(card, J("""{"selected":1}""")));
    }

    [Fact]
    public void Matching_RequiresEveryPairAndRejectsDuplicates()
    {
        var card = Card("""
            {"type":"matching","question":"Match",
             "pairs":[{"item":"int","answer":"67"},{"item":"String","answer":"Hello"}]}
            """);

        Assert.True(DeckStudy.IsCorrect(card, J("""
            {"pairs":[["int","67"],["String","Hello"]]}
            """)));
        Assert.False(DeckStudy.IsCorrect(card, J("""
            {"pairs":[["int","Hello"],["String","67"]]}
            """)));
        Assert.False(DeckStudy.IsCorrect(card, J("""
            {"pairs":[["int","67"],["int","67"]]}
            """)));
    }

    [Fact]
    public void Fill_IgnoresSpaces()
    {
        var card = Card("""
            {"type":"fill-blank-code","question":"Loop",
             "parts":[{"text":"for (int i = 0; i "},{"blank":0},{"text":" 3; i++) {"}],
             "answers":["<"]}
            """);

        Assert.True(DeckStudy.IsCorrect(card, J("""{"blanks":[" < "]}""")));
        Assert.False(DeckStudy.IsCorrect(card, J("""{"blanks":[">"]}""")));

        var result = DeckStudy.Check(card, J("""{"blanks":[">"]}"""));
        Assert.False(result.Correct);
        Assert.Equal(new[] { 0 }, result.Wrong);
    }

    [Fact]
    public void Fill_KeepsSpacesInsideTheAnswer()
    {
        var card = Card("""
            {"type":"fill-blank-code","question":"Type the declaration",
             "parts":[{"text":"{{0}}"}],"answers":["int x"]}
            """);

        Assert.False(DeckStudy.IsCorrect(card, J("""{"blanks":["intx"]}""")));
        Assert.True(DeckStudy.IsCorrect(card, J("""{"blanks":["  int   x  "]}""")));
    }

    [Fact]
    public void DragDrop_RequiresTheExactChipInEachBlank()
    {
        var card = Card("""
            {"type":"drag-drop-code","question":"Loop",
             "parts":[{"text":"while (count "},{"blank":0},{"text":" 0) {"}],
             "answers":[">"],"decoys":["<"]}
            """);

        Assert.True(DeckStudy.IsCorrect(card, J("""{"chips":[">"]}""")));
        Assert.False(DeckStudy.IsCorrect(card, J("""{"chips":["<"]}""")));
    }

    [Fact]
    public void SanitizedQuestions_DoNotContainAnswerKeys()
    {
        var cards = """
            [{"type":"multiple-choice","question":"Pick","options":["A","B"],"correct":1},
             {"type":"true-false","question":"True?","answer":true},
             {"type":"matching","question":"Match","pairs":[{"item":"a","answer":"b"},{"item":"c","answer":"d"}]},
             {"type":"fill-blank-code","question":"Fill","parts":[{"text":"x "},{"blank":0}],"answers":["y"]},
             {"type":"drag-drop-code","question":"Drag","parts":[{"text":"x "},{"blank":0}],"answers":["y"],"decoys":["z"]}]
            """;

        var json = JsonSerializer.Serialize(DeckStudy.Questions(cards));

        Assert.DoesNotContain("\"correct\"", json);
        Assert.DoesNotContain("\"answer\"", json);
        Assert.DoesNotContain("\"answers\"", json);
        Assert.DoesNotContain("\"decoys\"", json);
    }

    [Fact]
    public void Hint_OnlyOffersAWrongOptionThatWasNotRemoved()
    {
        var card = Card("""
            {"type":"multiple-choice","question":"Pick","options":["A","B","C","D"],"correct":0}
            """);

        var hint = DeckStudy.Hint(card, new[] { 1, 2 });
        Assert.Equal(3, hint);
    }
}
