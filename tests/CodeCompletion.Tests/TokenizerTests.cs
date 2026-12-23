using System.Text;
using CodeCompletion.Text;

namespace CodeCompletion.Tests;

public class TokenizerTests
{
    [Theory]
    [InlineData("", TokenCategory.Empty)]
    [InlineData(" ", TokenCategory.WhiteSpace)]
    [InlineData("\t", TokenCategory.WhiteSpace)]
    [InlineData("名前", TokenCategory.Identifier)]
    [InlineData("_name", TokenCategory.Identifier)]
    [InlineData("abcαβγあいう亜", TokenCategory.Identifier)]
    [InlineData("𩸽", TokenCategory.Identifier)]
    [InlineData("𩸽魚", TokenCategory.Identifier)]
    [InlineData("😀", TokenCategory.Unknown)]
    [InlineData("-12", TokenCategory.Number)]
    [InlineData(".length", TokenCategory.DotIntrinsics)]
    [InlineData("\"text\"", TokenCategory.String)]
    [InlineData("<=", TokenCategory.Comparison)]
    [InlineData("&", TokenCategory.Conjunction)]
    [InlineData("(", TokenCategory.Punctuation)]
    [InlineData("?", TokenCategory.Unknown)]
    public void CategorizeRecognizesFirstCharacter(string text, TokenCategory expected)
        => Assert.Equal(expected, Tokenizer.Categorize(text));

    [Fact]
    public void CategorizeHandlesUnpairedSurrogates()
    {
        Assert.Equal(TokenCategory.Unknown, Tokenizer.Categorize("\uD842"));
        Assert.Equal(TokenCategory.Unknown, Tokenizer.Categorize("\uD842a"));
        Assert.Equal(TokenCategory.Unknown, Tokenizer.Categorize("\uDC00"));
        Assert.Equal(TokenCategory.Identifier, Tokenizer.Categorize("a\uD842"));
    }

    [Theory]
    [InlineData("", 'a', TokenSplit.Insert)]
    [InlineData("name", '1', TokenSplit.Insert)]
    [InlineData("name", ' ', TokenSplit.Split)]
    [InlineData("name", '=', TokenSplit.SplitThenInsert)]
    [InlineData(".len", 'g', TokenSplit.Insert)]
    [InlineData(".len", '1', TokenSplit.SplitThenInsert)]
    [InlineData("12", '.', TokenSplit.Insert)]
    [InlineData("12", 'a', TokenSplit.SplitThenInsert)]
    [InlineData("\"hello", '"', TokenSplit.InsertThenSplit)]
    [InlineData("<", '=', TokenSplit.Insert)]
    [InlineData("<", '3', TokenSplit.SplitThenInsert)]
    public void CategorizeDeterminesTokenBoundary(string text, char next, TokenSplit expected)
        => Assert.Equal(expected, Tokenizer.Categorize(text, new Rune(next)));

    [Theory]
    [InlineData("名前", "𩸽", TokenSplit.Insert)]
    [InlineData("𩸽", "魚", TokenSplit.Insert)]
    [InlineData("𩸽", "=", TokenSplit.SplitThenInsert)]
    [InlineData("名前", "😀", TokenSplit.SplitThenInsert)]
    [InlineData(".len", "𩸽", TokenSplit.SplitThenInsert)]
    [InlineData("\"魚", "𩸽", TokenSplit.Insert)]
    [InlineData("\"魚", "😀", TokenSplit.Insert)]
    public void CategorizeDeterminesBoundaryForUnicodeScalars(string text, string next, TokenSplit expected)
        => Assert.Equal(expected, Tokenizer.Categorize(text, Rune.GetRuneAt(next, 0)));

    [Theory]
    [InlineData(TokenCategory.Identifier, TokenCategory.Number, true)]
    [InlineData(TokenCategory.String, TokenCategory.Identifier, true)]
    [InlineData(TokenCategory.DotIntrinsics, TokenCategory.String, true)]
    [InlineData(TokenCategory.Identifier, TokenCategory.Comparison, false)]
    [InlineData(TokenCategory.Comparison, TokenCategory.Number, false)]
    [InlineData(TokenCategory.Empty, TokenCategory.Identifier, false)]
    public void NeedsWhitespaceDependsOnBothCategories(TokenCategory left, TokenCategory right, bool expected)
        => Assert.Equal(expected, Tokenizer.NeedsWhitespace(left, right));
}
