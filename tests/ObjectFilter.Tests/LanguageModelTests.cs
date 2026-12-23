using System.ComponentModel;
using CodeCompletion.Completion;
using CodeCompletion.Text;
using ObjectFilter.Completion;
using ObjectFilter.Reflection;

namespace ObjectFilter.Tests;

public class LanguageModelTests
{
    public sealed class Item
    {
        public int Count { get; set; }
        public bool Enabled { get; set; }
        public int[] Scores { get; set; } = [];
        public double Temperature { get; set; }

        [Description("魚の数 🐟 𩸽! 42")]
        public int FishCount { get; set; }

        [Description("産地・地域 (日本)")]
        public string 産地 { get; set; } = "";

        [Description("Population size")]
        public int 人口 { get; set; }
    }

    private static string[] GetCandidates(string text)
    {
        var buffer = new TextBuffer();
        buffer.Reset(text);
        var model = new LanguageModel(new(typeof(Item), new DefaultTypeProvider()));
        var result = model.GetCandidates(buffer);
        Assert.Null(result.Error);
        var list = Assert.IsType<CandidateList>(result.Value);
        return list.Candidates.Select(candidate => candidate.Text).ToArray();
    }

    [Fact]
    public void EmptyInputSuggestsRootProperties()
    {
        var candidates = GetCandidates("");
        Assert.Contains("Count", candidates);
        Assert.Contains("Enabled", candidates);
    }

    [Fact]
    public void BooleanComparisonSuggestsBooleanValues()
    {
        var candidates = GetCandidates("Enabled= ");
        Assert.Equal(new[] { "true", "false" }, candidates);
    }

    [Fact]
    public void RootCandidatesIncludePropertyDescriptions()
    {
        var buffer = new TextBuffer();
        var language = new LanguageModel(new(typeof(Item), new DefaultTypeProvider()));
        var result = language.GetCandidates(buffer);
        Assert.Null(result.Error);
        var list = Assert.IsType<CandidateList>(result.Value);
        var candidates = list.Candidates.ToArray();

        Assert.Equal("魚の数 🐟 𩸽! 42", Assert.Single(candidates, c => c.Text == nameof(Item.FishCount)).Description);
        Assert.Equal("産地・地域 (日本)", Assert.Single(candidates, c => c.Text == nameof(Item.産地)).Description);
        Assert.Equal("Population size", Assert.Single(candidates, c => c.Text == nameof(Item.人口)).Description);
    }

    [Theory]
    [InlineData("Missing=1", ErrorCode.PropertyNotFound, 0)]
    [InlineData("Count Missing=1", ErrorCode.PropertyNotFound, 1)]
    [InlineData("Count .any=1", ErrorCode.InvalidIntrinsic, 1)]
    [InlineData("Count .unknown=1", ErrorCode.InvalidIntrinsic, 1)]
    public void CommittedInvalidMemberReturnsError(string text, ErrorCode code, int tokenIndex)
    {
        var buffer = new TextBuffer();
        buffer.Reset(text);
        var model = new LanguageModel(new(typeof(Item), new DefaultTypeProvider()));

        var result = model.GetCandidates(buffer);

        Assert.NotNull(result.Error);
        Assert.Equal((int)code, result.Error.Code);
        Assert.Equal(tokenIndex..(tokenIndex + 1), result.Error.Span);
        Assert.Null(result.Value);
    }

    [Theory]
    [InlineData("Cou")]
    [InlineData("Enabled=true&Count=1")]
    [InlineData("産地=Tokyo&Count=1")]
    [InlineData("(Count=1|Enabled=false)")]
    [InlineData("Scores .any=1")]
    [InlineData("Scores .length=1")]
    [InlineData("Temperature .round=1")]
    public void ValidOrInProgressInputDoesNotReportMemberErrors(string text)
    {
        var buffer = new TextBuffer();
        buffer.Reset(text);
        var model = new LanguageModel(new(typeof(Item), new DefaultTypeProvider()));
        Assert.Null(model.GetCandidates(buffer).Error);
    }

    [Fact]
    public void CompletionClearsCandidatesAndDescriptionWhenGenerationFails()
    {
        var completion = new CompletionModel(new LanguageModel(new(typeof(Item), new DefaultTypeProvider())));
        completion.Reset("Enabled= ");
        Assert.NotEmpty(completion.Candidates);
        Assert.NotNull(completion.Description);
        completion.Next();
        Assert.Equal(1, completion.SelectedCandidateIndex);

        var error = completion.Reset("Missing=1");
        Assert.Equal((int)ErrorCode.PropertyNotFound, error?.Code);
        Assert.Empty(completion.Candidates);
        Assert.Null(completion.Description);
        Assert.Equal(0, completion.SelectedCandidateIndex);
        Assert.False(completion.Complete());

        Assert.Null(completion.Reset("Enabled= "));
        Assert.Equal(["true", "false"], completion.Candidates.Select(c => c.Text));
    }

    [Fact]
    public void CompletionClearsErrorWhenCursorReturnsToInvalidMember()
    {
        var completion = new CompletionModel(new LanguageModel(new(typeof(Item), new DefaultTypeProvider())));
        var error = completion.Reset("Missing=1");
        Assert.Equal((int)ErrorCode.PropertyNotFound, error?.Code);
        Assert.Empty(completion.Candidates);

        completion.Prev();
        completion.Texts.Move(CursorMove.StartText);
        Assert.Null(completion.Refresh());
        Assert.Equal(0, completion.SelectedCandidateIndex);
        completion.Texts.Move(CursorMove.EndText);
        error = completion.Refresh();
        Assert.Equal((int)ErrorCode.PropertyNotFound, error?.Code);

        Assert.Null(completion.Reset("Count=1"));
    }

    [Fact]
    public void CompletesNonAsciiPropertyNames()
    {
        AssertCompletion("産", nameof(Item.産地), "産地・地域 (日本)");
        AssertCompletion("人口", nameof(Item.人口), "Population size");
    }

    [Fact]
    public void CompletesPropertyByDescriptionContainingSymbolsAndSupplementaryCharacters()
    {
        AssertCompletion("魚", nameof(Item.FishCount), "魚の数 🐟 𩸽! 42");
        AssertCompletion("𩸽", nameof(Item.FishCount), "魚の数 🐟 𩸽! 42");
        AssertCompletion("population", nameof(Item.人口), "Population size");
    }

    private static void AssertCompletion(string input, string expectedName, string expectedDescription)
    {
        var language = new LanguageModel(new(typeof(Item), new DefaultTypeProvider()));
        var completion = new CompletionModel(language);
        completion.Reset(input);

        var candidate = Assert.Single(completion.Candidates, c => c.Text == expectedName);
        Assert.Equal(expectedDescription, candidate.Description);
        Assert.Equal(expectedName, completion.Candidates[0].Text);
        Assert.True(completion.Complete());
        Assert.Equal(expectedName, completion.Texts.ToString());
    }
}
