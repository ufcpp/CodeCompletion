using CodeCompletion.Completion;

namespace CodeCompletion.Tests;

public class HistoryModelTests
{
    [Fact]
    public void HistoryDeduplicatesAndRespectsCapacity()
    {
        var history = new HistoryModel(new Language(new(null, [])), 2);
        history.AddHistory("""
            first
            second
            first
            third
            """);
        Assert.Equal("second\nthird", history.ToString());
        history.Next();
        Assert.Equal("second", history.Texts.ToString());
        history.Next();
        Assert.Equal("third", history.Texts.ToString());
        history.ClearHistory();
        Assert.Equal("", history.ToString());
    }

    [Fact]
    public void SerializedHistoryRestoresOrderAndAllowsFurtherSaving()
    {
        var language = new Language(new(null, []));
        var original = new HistoryModel(language, 3);
        original.AddHistory("first\nsecond\nthird");

        var restored = new HistoryModel(language, 3);
        restored.AddHistory(original.ToString());
        restored.Completion.Reset("");
        Assert.Equal("", restored.Texts.ToString());
        Assert.Equal(original.ToString(), restored.ToString());

        restored.Next();
        Assert.Equal("second", restored.Texts.ToString());
        restored.Prev();
        Assert.Equal("third", restored.Texts.ToString());
        restored.AddHistory("fourth");
        Assert.Equal("second\nthird\nfourth", restored.ToString());
    }

    [Fact]
    public void SelectingHistoryRefreshesCompletionForSelectedText()
    {
        var language = new Language(new("choices", [new("apple"), new("apricot"), new("banana"), new("blueberry")]));
        var history = new HistoryModel(language);
        history.AddHistory("ap\nba");
        history.Completion.Reset("bl");
        Assert.Equal(["blueberry"], history.Completion.Candidates.Select(c => c.Text));

        history.Next();
        Assert.Equal("ap", history.Texts.ToString());
        Assert.Equal(["apple", "apricot"], history.Completion.Candidates.Select(c => c.Text));

        history.Prev();
        Assert.Equal("ba", history.Texts.ToString());
        Assert.Equal(["banana"], history.Completion.Candidates.Select(c => c.Text));

        history.Prev();
        Assert.Equal("ap", history.Texts.ToString());
        Assert.Equal(["apple", "apricot"], history.Completion.Candidates.Select(c => c.Text));
    }
}
