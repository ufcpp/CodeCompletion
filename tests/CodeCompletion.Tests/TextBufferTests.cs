using CodeCompletion.Text;

namespace CodeCompletion.Tests;

public class TextBufferTests
{
    [Theory]
    [InlineData("Name = 123 & Age >= 18", "Name=123&Age>=18", 22, new[] { "Name", "=", "123", "&", "Age", ">=", "18" })]
    [InlineData("Name=123&Age>=18", "Name=123&Age>=18", 22, new[] { "Name", "=", "123", "&", "Age", ">=", "18" })]
    [InlineData("価格<=350", "価格<=350", 9, new[] { "価格", "<=", "350" })]
    [InlineData("𩸽価格<=350", "𩸽価格<=350", 11, new[] { "𩸽価格", "<=", "350" })]
    public void ResetTokenizesAndFormatsExpression(string source, string formatted, int totalLength, string[] tokens)
    {
        var buffer = new TextBuffer();
        buffer.Reset(source);
        Assert.Equal(tokens, buffer.Tokens.ToArray().Select(t => t.Span.ToString()));
        Assert.Equal(formatted, buffer.ToString());
        Assert.Equal(totalLength, buffer.TotalLength);
        Assert.Equal(totalLength, buffer.Cursor);
        Assert.Equal((tokens.Length - 1, tokens[^1].Length), buffer.GetPosition());
    }

    [Fact]
    public void ResetPreservesUnicodeInUnspacedExpression()
    {
        var buffer = new TextBuffer();
        buffer.Reset("名前=\"東京𩸽😀\"&年齢>=18");

        Assert.Equal(["名前", "=", "\"東京𩸽😀\"", "&", "年齢", ">=", "18"], buffer.Tokens.ToArray().Select(t => t.Span.ToString()));
        Assert.Equal("名前=\"東京𩸽😀\"&年齢>=18", buffer.ToString());
        Assert.Equal(24, buffer.TotalLength);
        Assert.Equal(24, buffer.Cursor);
        Assert.Equal((6, 2), buffer.GetPosition());
    }

    [Fact]
    public void RemoveFromUnspacedExpressionPreservesOtherTokens()
    {
        var buffer = new TextBuffer();
        buffer.Reset("Age>=18");
        buffer.Move(CursorMove.StartText);
        buffer.Move(CursorMove.EndToken);
        buffer.Move(CursorMove.Forward);
        buffer.Move(CursorMove.EndToken);
        buffer.Move(CursorMove.Forward);
        Assert.Equal((2, 0), buffer.GetPosition());

        buffer.Remove(CursorMove.Forward);

        Assert.Equal(["Age", ">=", "8"], buffer.Tokens.ToArray().Select(t => t.Span.ToString()));
        Assert.Equal("Age>=8", buffer.ToString());
        Assert.Equal(7, buffer.Cursor);
        Assert.Equal((2, 0), buffer.GetPosition());
    }

    [Fact]
    public void MergeUnicodeTokensPreservesTextAndCursor()
    {
        var buffer = new TextBuffer();
        buffer.Reset("東京 大阪");
        buffer.Move(CursorMove.StartText);
        buffer.Move(CursorMove.EndToken);
        buffer.Remove(CursorMove.Forward);

        Assert.Equal(["東京大阪"], buffer.Tokens.ToArray().Select(t => t.Span.ToString()));
        Assert.Equal("東京大阪", buffer.ToString());
        Assert.Equal(2, buffer.Cursor);
        Assert.Equal((0, 2), buffer.GetPosition());
        buffer.Remove(CursorMove.Back);
        Assert.Equal("東大阪", buffer.ToString());
        Assert.Equal(1, buffer.Cursor);
    }

    [Theory]
    [InlineData(CursorMove.Forward, false, 3)]
    [InlineData(CursorMove.EndToken, false, 3)]
    [InlineData(CursorMove.Back, true, 3)]
    [InlineData(CursorMove.StartToken, true, 3)]
    [InlineData(CursorMove.Forward, false, 24)]
    [InlineData(CursorMove.EndToken, false, 24)]
    [InlineData(CursorMove.Back, true, 24)]
    [InlineData(CursorMove.StartToken, true, 24)]
    public void RemoveAtTokenBoundaryMergesTokens(CursorMove move, bool fromNextToken, int length)
    {
        var left = new string('a', length);
        var right = new string('b', length);
        var buffer = new TextBuffer();
        buffer.Reset($"{left} {right} tail");
        buffer.Move(CursorMove.StartText);
        buffer.Move(CursorMove.EndToken);
        if (fromNextToken) buffer.Move(CursorMove.Forward);

        buffer.Remove(move);

        Assert.Equal([left + right, "tail"], buffer.Tokens.ToArray().Select(t => t.Span.ToString()));
        Assert.Equal($"{left}{right} tail", buffer.ToString());
        Assert.Equal(left.Length, buffer.Cursor);
        Assert.Equal((0, left.Length), buffer.GetPosition());
        Assert.Equal(left.Length + right.Length + 1 + "tail".Length, buffer.TotalLength);
        buffer.Move(CursorMove.EndText);
        Assert.Equal((1, 4), buffer.GetPosition());
    }

    [Fact]
    public void RemovingPastTextBoundaryDoesNotChangeText()
    {
        var buffer = new TextBuffer();
        buffer.Reset("abc");
        buffer.Remove(CursorMove.Forward);
        buffer.Remove(CursorMove.EndToken);
        Assert.Equal("abc", buffer.ToString());
        Assert.Equal(3, buffer.Cursor);
        buffer.Move(CursorMove.StartText);
        buffer.Remove(CursorMove.Back);
        buffer.Remove(CursorMove.StartToken);
        Assert.Equal("abc", buffer.ToString());
        Assert.Equal(0, buffer.Cursor);
    }

    [Fact]
    public void RemoveWithinTokenUpdatesTextAndCursor()
    {
        var buffer = new TextBuffer();
        buffer.Reset("abc");
        buffer.Move(CursorMove.Back);
        buffer.Remove(CursorMove.Back);
        Assert.Equal("ac", buffer.ToString());
        Assert.Equal(1, buffer.Cursor);
        buffer.Remove(CursorMove.Forward);
        Assert.Equal("a", buffer.ToString());
        Assert.Equal(1, buffer.Cursor);
    }

    [Fact]
    public void ReplaceCreatesEmptyNextTokenAndMovesCursor()
    {
        var buffer = new TextBuffer();
        buffer.Reset("abc");
        buffer.Replace("hello");
        Assert.Equal("hello", buffer.ToString());
        Assert.Equal(2, buffer.Tokens.Length);
        Assert.Equal((1, 0), buffer.GetPosition());
        Assert.True(buffer.GetCurrentToken().IsEmpty);
    }

    [Theory]
    [InlineData("alpha beta")]
    [InlineData("𩸽価格<=350")]
    [InlineData("\"text\"")]
    [InlineData("")]
    public void CursorPositionMatchesArbitraryPositionWhileMoving(string text)
    {
        var buffer = new TextBuffer();
        buffer.Reset(text);
        AssertCurrentPosition(buffer);

        foreach (var move in new[] { CursorMove.Back, CursorMove.Forward })
        {
            for (var i = 0; i <= buffer.TotalLength; i++)
            {
                buffer.Move(move);
                AssertCurrentPosition(buffer);
            }
        }

        foreach (var move in new[] { CursorMove.StartText, CursorMove.EndToken, CursorMove.EndToken,
                                     CursorMove.StartToken, CursorMove.StartToken, CursorMove.EndText })
        {
            buffer.Move(move);
            AssertCurrentPosition(buffer);
        }
    }

    [Theory]
    [InlineData(CursorMove.Back)]
    [InlineData(CursorMove.Forward)]
    [InlineData(CursorMove.StartToken)]
    [InlineData(CursorMove.EndToken)]
    public void CursorPositionMatchesArbitraryPositionAfterEdits(CursorMove remove)
    {
        var buffer = new TextBuffer();
        buffer.Reset("alpha beta");
        buffer.Move(CursorMove.StartText);
        buffer.Move(CursorMove.EndToken);
        buffer.Move(CursorMove.Forward);
        buffer.Move(CursorMove.Forward);
        buffer.Remove(remove);
        AssertCurrentPosition(buffer);

        buffer.Insert("𩸽");
        AssertCurrentPosition(buffer);
        buffer.Insert("=");
        AssertCurrentPosition(buffer);
        buffer.Insert(" ");
        AssertCurrentPosition(buffer);
        buffer.Replace("replacement");
        AssertCurrentPosition(buffer);
        buffer.Replace("");
        AssertCurrentPosition(buffer);

        buffer.Move(CursorMove.Back);
        AssertCurrentPosition(buffer);
        buffer.Remove(CursorMove.Back);
        AssertCurrentPosition(buffer);
        buffer.Move(CursorMove.StartText);
        AssertCurrentPosition(buffer);
        buffer.Remove(CursorMove.Forward);
        AssertCurrentPosition(buffer);
        buffer.Reset("\"quoted\"");
        AssertCurrentPosition(buffer);
        buffer.Reset("");
        AssertCurrentPosition(buffer);
    }

    [Fact]
    public void SplitAndReplaceInMiddleOfTextKeepCursorOnNewTokens()
    {
        var buffer = new TextBuffer();
        buffer.Reset("alpha beta");
        buffer.Move(CursorMove.StartText);
        buffer.Move(CursorMove.Forward);
        buffer.Move(CursorMove.Forward);

        buffer.Insert("=");
        Assert.Equal(["al", "=pha", "beta"], buffer.Tokens.ToArray().Select(t => t.Span.ToString()));
        Assert.Equal(4, buffer.Cursor);
        Assert.Equal((1, 1), buffer.GetPosition());
        AssertCurrentPosition(buffer);

        buffer.Replace("!");
        Assert.Equal(["al", "!", "", "beta"], buffer.Tokens.ToArray().Select(t => t.Span.ToString()));
        Assert.Equal(5, buffer.Cursor);
        Assert.Equal((2, 0), buffer.GetPosition());
        AssertCurrentPosition(buffer);

        buffer.Move(CursorMove.Back);
        Assert.Equal(4, buffer.Cursor);
        Assert.Equal((1, 1), buffer.GetPosition());
        AssertCurrentPosition(buffer);
    }

    private static void AssertCurrentPosition(TextBuffer buffer)
    {
        var position = buffer.GetPosition(buffer.Cursor);
        Assert.Equal(position, buffer.GetPosition());
        Assert.Equal(buffer.Tokens[position.tokenIndex].Span.ToString(), buffer.GetCurrentToken().ToString());
    }

    [Fact]
    public void TryFormatReportsInsufficientDestination()
    {
        var buffer = new TextBuffer();
        buffer.Reset("ab cd");
        Span<char> destination = stackalloc char[4];
        Assert.False(buffer.TryFormat(destination, out _, default, null));
        Span<char> sufficient = stackalloc char[5];
        Assert.True(buffer.TryFormat(sufficient, out var written, default, null));
        Assert.Equal(5, written);
        Assert.Equal("ab cd", sufficient.ToString());
    }
}
