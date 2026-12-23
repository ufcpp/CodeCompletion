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

        [Description("魚の数 🐟 𩸽! 42")]
        public int FishCount { get; set; }

        [Description("産地・地域 (日本)")]
        public string 産地 { get; set; } = "";

        [Description("Population size")]
        public int 人口 { get; set; }
    }

    private static (int tokenIndex, string[] candidates) GetCandidates(string text)
    {
        var buffer = new TextBuffer();
        buffer.Reset(text);
        var model = new LanguageModel(new(typeof(Item), new DefaultTypeProvider()));
        var (index, list) = model.GetCandidates(buffer);
        return (index, list.Candidates.Select(candidate => candidate.Text).ToArray());
    }

    [Fact]
    public void EmptyInputSuggestsRootProperties()
    {
        var (index, candidates) = GetCandidates("");
        Assert.Equal(0, index);
        Assert.Contains("Count", candidates);
        Assert.Contains("Enabled", candidates);
    }

    [Fact]
    public void BooleanComparisonSuggestsBooleanValues()
    {
        var (index, candidates) = GetCandidates("Enabled= ");
        Assert.Equal(2, index);
        Assert.Equal(new[] { "true", "false" }, candidates);
    }

    [Fact]
    public void RootCandidatesIncludePropertyDescriptions()
    {
        var buffer = new TextBuffer();
        var language = new LanguageModel(new(typeof(Item), new DefaultTypeProvider()));
        var (_, list) = language.GetCandidates(buffer);
        var candidates = list.Candidates.ToArray();

        Assert.Equal("魚の数 🐟 𩸽! 42", Assert.Single(candidates, c => c.Text == nameof(Item.FishCount)).Description);
        Assert.Equal("産地・地域 (日本)", Assert.Single(candidates, c => c.Text == nameof(Item.産地)).Description);
        Assert.Equal("Population size", Assert.Single(candidates, c => c.Text == nameof(Item.人口)).Description);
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
