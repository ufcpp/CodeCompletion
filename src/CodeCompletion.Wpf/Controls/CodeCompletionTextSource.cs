using CodeCompletion.Text;
using CodeCompletion.ViewModels;
using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace CodeCompletion.Controls;

internal class CodeCompletionTextSource(ViewModel viewModel, CommonTextProperties textRunProperties, double lineHeight) : TextSource
{
    public int Length => viewModel.Texts.TotalLength;
    public int CaretIndex => viewModel.Texts.Cursor;

    public GenericTextParagraphProperties ParagraphProperties { get; } = new(lineHeight, textRunProperties);

    public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit)
    {
        var buffer = viewModel.Texts;
        var (tokenIndex, tokenPosition) = buffer.GetPosition(textSourceCharacterIndexLimit);
        var array = buffer.Tokens[tokenIndex].ArraySegment;

        var range = new CharacterBufferRange(array.Array, 0, tokenPosition);

        return new(tokenPosition, new(CultureInfo.InvariantCulture, range));
    }

    public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex)
    {
        throw new NotImplementedException();
    }

    public override TextRun GetTextRun(int textSourceCharacterIndex)
    {
        var buffer = viewModel.Texts;

        if (textSourceCharacterIndex > buffer.TotalLength) return _end;

        var (tokenIndex, tokenPosition) = buffer.GetPosition(textSourceCharacterIndex);
        var array = buffer.Tokens[tokenIndex].ArraySegment;

        if (array.Count == 0) return new TextCharacters(" ", GetTextRunProperties(0));
        if (array.Count == tokenPosition) return new TextCharacters(" ", GetTextRunProperties(0));

        var props = viewModel.IsErrorToken(tokenIndex)
            ? new GenericTextRunProperties(_tokenBrushes[GetBrushIndex(buffer.Tokens[tokenIndex].Span)], textRunProperties, ErrorStyle.Background, ErrorStyle.Decorations)
            : GetTextRunProperties(buffer.Tokens[tokenIndex].Span);
        return new TextCharacters(array.Array, 0, array.Count, props);
    }

    private static readonly TextEndOfParagraph _end = new(1);

    private GenericTextRunProperties GetTextRunProperties(int i)
    {
        return _runProps[i] ?? new(_tokenBrushes[i], textRunProperties);
    }

    private GenericTextRunProperties GetTextRunProperties(ReadOnlySpan<char> token)
    {
        var i = GetBrushIndex(token);
        return GetTextRunProperties(i);
    }

    private static bool IsKeyword(ReadOnlySpan<char> token) => token switch
    {
        "true" or "false" or "null" => true,
        _ => false,
    };

    private static readonly Brush[] _tokenBrushes =
    [
        Brushes.Black,
        Brushes.Navy, // 1: property
        Brushes.DarkGreen, // 2: primitive property (判定コスト高すぎるんで現状、欠番)
        Brushes.Blue, // 3: keyword
        Brushes.SaddleBrown, // 4: intrinsics
        Brushes.DarkRed, // 5: literal
        Brushes.Indigo, // 6: comparison
        Brushes.Violet, // 7: conjunction
        Brushes.Purple, // 8: punctuation
    ];

    private static int GetBrushIndex(ReadOnlySpan<char> token) => Tokenizer.Categorize(token) switch
    {
        TokenCategory.Identifier => IsKeyword(token) ? 3 : 1,
        TokenCategory.DotIntrinsics => 4,
        TokenCategory.Number or TokenCategory.String => 5,
        TokenCategory.Comparison => 6,
        TokenCategory.Conjunction => 7,
        TokenCategory.Punctuation => 8,
        _ => 0,
    };

    //private static int GetBrushIndex(TypedToken? token) => token switch
    //{
    //    PropertyToken => 1,
    //    PrimitivePropertyToken => 2,
    //    CompareToken => 3,
    //    LiteralToken => 4,
    //    KeywordToken => 5,
    //    _ => 0,
    //};

    private readonly GenericTextRunProperties?[] _runProps = new GenericTextRunProperties[_tokenBrushes.Length];
}
