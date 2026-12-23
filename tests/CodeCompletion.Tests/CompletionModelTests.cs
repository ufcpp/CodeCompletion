using CodeCompletion.Completion;
using CodeCompletion.Text;

namespace CodeCompletion.Tests;

public class CompletionModelTests
{
    [Fact]
    public void RefreshOrdersMatchesAndCompleteInsertsSelectedCandidate()
    {
        var language = new Language(new("choices", [new("apple"), new("Apple"), new("pineapple"), new("other", "apple description"), new("none")]));
        var model = new CompletionModel(language);
        model.Reset("app");
        Assert.Equal("choices", model.Description);
        Assert.Equal(["apple", "Apple", "pineapple", "other"], model.Candidates.Select(c => c.Text));
        model.Next();
        Assert.True(model.Complete());
        Assert.Equal("Apple", model.Texts.ToString());
        Assert.Equal(0, model.SelectedCandidateIndex);
    }

    [Theory]
    [InlineData(new[] { "alpha", "beta", "gamma" }, true, 0, "alpha")]
    [InlineData(new[] { "alpha", "beta", "gamma" }, true, 1, "beta")]
    [InlineData(new[] { "alpha", "beta", "gamma" }, true, 2, "gamma")]
    [InlineData(new[] { "alpha", "beta", "gamma" }, true, 3, "alpha")]
    [InlineData(new[] { "alpha", "beta", "gamma" }, true, 4, "beta")]
    [InlineData(new[] { "赤", "青", "緑", "黄" }, false, 1, "黄")]
    [InlineData(new[] { "赤", "青", "緑", "黄" }, false, 2, "緑")]
    [InlineData(new[] { "赤", "青", "緑", "黄" }, false, 4, "赤")]
    [InlineData(new[] { "赤", "青", "緑", "黄" }, false, 5, "黄")]
    public void CompleteInsertsCandidateSelectedByNextOrPrev(string[] candidates, bool forward, int moves, string expected)
    {
        var language = new Language(new(null, candidates.Select(text => new Candidate(text))));
        var model = new CompletionModel(language);
        model.Reset("");

        for (var i = 0; i < moves; i++)
        {
            if (forward) model.Next();
            else model.Prev();
        }

        Assert.True(model.Complete());
        Assert.Equal(expected, model.Texts.ToString());
    }

    [Fact]
    public void ConsecutiveCompletionsAppendSelectedCandidates()
    {
        var model = new CompletionModel(new Language(new(null, [new("alpha"), new("beta"), new("gamma")])));
        model.Reset("");

        Assert.True(model.Complete());
        Assert.Equal("alpha", model.Texts.ToString());

        model.Refresh();
        model.Next();
        Assert.True(model.Complete());
        Assert.Equal("alpha beta", model.Texts.ToString());

        model.Refresh();
        model.Next();
        model.Next();
        Assert.True(model.Complete());
        Assert.Equal("alpha beta gamma", model.Texts.ToString());

        model.Refresh();
        model.Prev();
        Assert.True(model.Complete());
        Assert.Equal("alpha beta gamma gamma", model.Texts.ToString());

        model.Refresh();
        model.Next();
        model.Prev();
        Assert.True(model.Complete());
        Assert.Equal("alpha beta gamma gamma alpha", model.Texts.ToString());
    }

    [Fact]
    public void RefreshAndCompleteUseTokenAtCursor()
    {
        var model = new CompletionModel(new Language(new(null, [new("apple"), new("beta")])));
        model.Reset("ap=be");
        Assert.Equal(["beta"], model.Candidates.Select(c => c.Text));

        model.Texts.Move(CursorMove.StartText);
        model.Refresh();
        Assert.Equal(["apple"], model.Candidates.Select(c => c.Text));
        Assert.True(model.Complete());
        Assert.Equal("apple=be", model.Texts.ToString());

        model.Texts.Move(CursorMove.EndText);
        model.Refresh();
        Assert.Equal(["beta"], model.Candidates.Select(c => c.Text));
        Assert.True(model.Complete());
        Assert.Equal("apple=beta", model.Texts.ToString());
    }

    [Fact]
    public void NoMatchingCandidatesCannotComplete()
    {
        var model = new CompletionModel(new Language(new(null, [new("apple")])));
        model.Reset("zzzz");
        Assert.Empty(model.Candidates);
        model.Prev();
        model.Prev();
        Assert.False(model.Complete());
        model.Next();
        model.Next();
        Assert.False(model.Complete());
        Assert.Equal("zzzz", model.Texts.ToString());
    }
}
