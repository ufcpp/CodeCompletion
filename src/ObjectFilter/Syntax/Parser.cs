using CodeCompletion;
using CodeCompletion.Text;

namespace ObjectFilter.Syntax;

public class Parser
{
    /// <summary>式を解析し、失敗した場合は空のノードと構文エラーを返す。</summary>
    /// <remarks>エラーの範囲はトークンのインデックスによる半開区間。</remarks>
    public static (Node node, Error? error) Parse(TextBuffer source)
    {
        var tokens = source.Tokens;
        var tokenCount = tokens.Length;
        while (tokenCount > 0 && tokens[tokenCount - 1].Span.IsEmpty) tokenCount--;
        var span = tokens[..tokenCount];
        var builder = new Builder();
        var (end, nodeIndex, error) = CommaExpression(span, 0, ref builder);
        var buckets = builder.GetBuckets();

        if (error == ErrorCode.None && end < span.Length)
            error = ErrorCode.SyntaxUnexpectedToken;

        if (error != ErrorCode.None)
        {
            var index = end < span.Length ? end : span.Length > 0 ? span.Length - 1 : 0;
            var range = tokens.Length == 0 ? 0..0 : index..(index + 1);
            return (default, new Error(range, (int)error));
        }

        return (new Node(source, buckets, nodeIndex), null);
    }

    /// <summary>
    /// comma_expression
    ///   | or_expression
    ///   | or_expression ',' comma_expression
    /// </summary>
    private static (int end, int nodeIndex, ErrorCode error) CommaExpression(ReadOnlySpan<Token> span, int start, ref Builder builder)
    {
        var (end, left, error) = OrExpression(span, start, ref builder);
        if (error != ErrorCode.None || !IsToken(span, end, ',')) return (end, left, error);
        (end, var right, error) = CommaExpression(span, end + 1, ref builder);
        if (error != ErrorCode.None) return (end, right, error);
        return (end, builder.New(new(start, end), NodeType.Comma, left, right), ErrorCode.None);
    }

    /// <summary>
    /// or_expression
    ///   | and_expression
    ///   | and_expression '|' or_expression
    /// </summary>
    private static (int end, int nodeIndex, ErrorCode error) OrExpression(ReadOnlySpan<Token> span, int start, ref Builder builder)
    {
        var (end, left, error) = AndExpression(span, start, ref builder);
        if (error != ErrorCode.None || !IsToken(span, end, '|')) return (end, left, error);
        (end, var right, error) = OrExpression(span, end + 1, ref builder);
        if (error != ErrorCode.None) return (end, right, error);
        return (end, builder.New(new(start, end), NodeType.Or, left, right), ErrorCode.None);
    }

    /// <summary>
    /// and_expression
    ///   | primary_expression
    ///   | primary_expression '&' and_expression
    /// </summary>
    private static (int end, int nodeIndex, ErrorCode error) AndExpression(ReadOnlySpan<Token> span, int start, ref Builder builder)
    {
        var (end, left, error) = TermExpression(span, start, ref builder);
        if (error != ErrorCode.None || !IsToken(span, end, '&')) return (end, left, error);
        (end, var right, error) = AndExpression(span, end + 1, ref builder);
        if (error != ErrorCode.None) return (end, right, error);
        return (end, builder.New(new(start, end), NodeType.And, left, right), ErrorCode.None);
    }

    /// <summary>
    /// term_expression
    ///   | '(' comma_expression ')'
    ///   | primary_expression
    /// </summary>
    private static (int end, int nodeIndex, ErrorCode error) TermExpression(ReadOnlySpan<Token> span, int start, ref Builder builder)
    {
        if (start >= span.Length || IsToken(span, start, ')') || IsConjunction(span, start))
            return (start, -1, ErrorCode.SyntaxMissingExpression);
        if (IsToken(span, start, '(')) return ParenthesizedExpression(span, start, ref builder);
        return MemberAccessExpression(span, start, ref builder);
    }

    private static (int end, int nodeIndex, ErrorCode error) ParenthesizedExpression(ReadOnlySpan<Token> span, int start, ref Builder builder)
    {
        var (end, nodeIndex, error) = CommaExpression(span, start + 1, ref builder);
        if (error != ErrorCode.None) return (end, nodeIndex, error);
        if (!IsToken(span, end, ')')) return (end, -1, ErrorCode.SyntaxMissingClosingParenthesis);
        return (end + 1, nodeIndex, ErrorCode.None);
    }

    /// <summary>
    /// primary_expression
    ///   | member_access_expression operator value
    ///   | member_access_expression '(' comma_expression ')'
    ///
    /// member_access_expression
    ///   | identifier
    ///   | identifier member_access_expression
    /// </summary>
    private static (int end, int nodeIndex, ErrorCode error) MemberAccessExpression(ReadOnlySpan<Token> span, int start, ref Builder builder)
    {
        if (start >= span.Length) return (start, -1, ErrorCode.SyntaxMissingOperator);

        var category = Tokenizer.Categorize(span[start].Span);
        if (category is TokenCategory.Identifier or TokenCategory.DotIntrinsics)
        {
            var (end, child, error) = MemberAccessExpression(span, start + 1, ref builder);
            if (error != ErrorCode.None) return (end, child, error);
            return (end, builder.New(new(start, end), NodeType.Member, child, -1), ErrorCode.None);
        }

        if (IsToken(span, start, '(')) return ParenthesizedExpression(span, start, ref builder);
        return Comparison(span, start, ref builder);
    }

    private static (int end, int nodeIndex, ErrorCode error) Comparison(ReadOnlySpan<Token> span, int start, ref Builder builder)
    {
        if (start >= span.Length) return (start, -1, ErrorCode.SyntaxMissingOperator);

        var op = span[start].Span switch
        {
            "=" => NodeType.Equal,
            "!=" => NodeType.NotEqual,
            "<" => NodeType.LessThan,
            "<=" => NodeType.LessThanOrEqual,
            ">" => NodeType.GreaterThan,
            ">=" => NodeType.GreaterThanOrEqual,
            "~" => NodeType.Regex,
            _ => NodeType.Null,
        };
        if (op == NodeType.Null)
        {
            var category = Tokenizer.Categorize(span[start].Span);
            var error = category is TokenCategory.Number or TokenCategory.String or TokenCategory.Conjunction or TokenCategory.Punctuation
                ? ErrorCode.SyntaxMissingOperator : ErrorCode.SyntaxUnexpectedToken;
            return (start, -1, error);
        }

        var position = start + 1;
        if (position >= span.Length || IsToken(span, position, ')') || IsConjunction(span, position))
            return (position, -1, ErrorCode.SyntaxMissingOperand);

        var value = span[position].Span;
        var valueCategory = Tokenizer.Categorize(value);
        if (valueCategory is not (TokenCategory.Identifier or TokenCategory.Number or TokenCategory.String))
            return (position, -1, ErrorCode.SyntaxUnexpectedToken);
        if (valueCategory == TokenCategory.String && (value.Length < 2 || value[^1] != value[0]))
            return (position, -1, ErrorCode.SyntaxUnterminatedString);

        var end = position + 1;
        return (end, builder.New(new(start, end), op, -1, -1), ErrorCode.None);
    }

    private static bool IsToken(ReadOnlySpan<Token> span, int position, char value)
        => position < span.Length && span[position].Span is [var c] && c == value;

    private static bool IsConjunction(ReadOnlySpan<Token> span, int position)
        => IsToken(span, position, ',') || IsToken(span, position, '|') || IsToken(span, position, '&');
}
