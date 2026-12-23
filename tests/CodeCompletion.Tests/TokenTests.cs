using CodeCompletion.Text;

namespace CodeCompletion.Tests;

public class TokenTests
{
    [Fact]
    public void InsertRemoveAndSplitPreserveText()
    {
        var token = new Token();
        token.Insert(0, "abcd");
        token.Insert(2, "XY");
        Assert.Equal("abXYcd", token.Span.ToString());

        token.Remove(1..3);
        Assert.Equal("aYcd", token.Span.ToString());
        var tail = token.Split(2);
        Assert.Equal("aY", token.Span.ToString());
        Assert.Equal("cd", tail.Span.ToString());
        Assert.Equal(2, token.Written);
        Assert.Equal("aY", new string(token.ArraySegment));
    }

    [Fact]
    public void ReplaceWithShorterTextAndClearToken()
    {
        var token = new Token();
        var text = new string('x', 100);
        token.Replace(text);
        Assert.Equal(text, token.Span.ToString());
        token.Replace("short");
        Assert.Equal("short", token.Span.ToString());
        var tail = token.Split(token.Written);
        Assert.Equal(0, tail.Span.Length);
        token.Replace("");
        Assert.Equal(0, token.Written);
    }

    [Fact]
    public void InsertIncrementallyPreservesText()
    {
        var token = new Token();
        var expected = "";
        int[] lengths = [1, 15, 25, 1, 1, 40, 1, 1, 63, 1, 110, 1, 200];

        for (var i = 0; i < lengths.Length; i++)
        {
            var text = new string((char)('a' + i), lengths[i]);
            var position = expected.Length / 2;
            expected = expected.Insert(position, text);
            token.Insert(position, text);

            Assert.Equal(expected, token.Span.ToString());
            Assert.Equal(expected.Length, token.Written);
        }
    }

    [Fact]
    public void ReplaceWithIncreasingLengthsPreservesText()
    {
        var token = new Token();
        int[] lengths = [1, 15, 31, 32, 33, 63, 64, 65, 127, 128, 129, 200, 255, 256, 257];

        foreach (var length in lengths)
        {
            var text = string.Concat(Enumerable.Range(0, length).Select(i => (char)('a' + i % 26)));
            token.Replace(text);

            Assert.Equal(text, token.Span.ToString());
            Assert.Equal(length, token.Written);
        }
    }
}
