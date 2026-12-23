using CodeCompletion.Text;
using ObjectFilter.Syntax;

namespace ObjectFilter.Tests;

public class ParserTests
{
    private static Node Parse(string source)
    {
        var buffer = new TextBuffer();
        buffer.Reset(source);
        var (node, _) = Parser.Parse(buffer);
        return node;
    }

    [Theory]
    [InlineData("=", NodeType.Equal)]
    [InlineData("!=", NodeType.NotEqual)]
    [InlineData("<", NodeType.LessThan)]
    [InlineData("<=", NodeType.LessThanOrEqual)]
    [InlineData(">", NodeType.GreaterThan)]
    [InlineData(">=", NodeType.GreaterThanOrEqual)]
    [InlineData("~", NodeType.Regex)]
    public void ParsesMemberComparison(string op, NodeType comparison)
    {
        var node = Parse($"Age{op}12");
        Assert.Equal(NodeType.Member, node.Type);
        Assert.Equal("Age", node.Span[0].Span.ToString());
        Assert.Equal(comparison, node.Left.Type);
        Assert.Equal("12", node.Left.Span[1].Span.ToString());
    }

    [Fact]
    public void ParsesNonAsciiIdentifiersAsMembersAndValues()
    {
        var node = Parse("𩸽 魚種=真鯛&温度>=12");

        Assert.Equal(NodeType.And, node.Type);
        Assert.Equal(NodeType.Member, node.Left.Type);
        Assert.Equal("𩸽", node.Left.Span[0].Span.ToString());
        Assert.Equal(NodeType.Member, node.Left.Left.Type);
        Assert.Equal("魚種", node.Left.Left.Span[0].Span.ToString());
        Assert.Equal(NodeType.Equal, node.Left.Left.Left.Type);
        Assert.Equal("=", node.Left.Left.Left.Span[0].Span.ToString());
        Assert.Equal("真鯛", node.Left.Left.Left.Span[1].Span.ToString());
        Assert.Equal(NodeType.Member, node.Right.Type);
        Assert.Equal("温度", node.Right.Span[0].Span.ToString());
        Assert.Equal(NodeType.GreaterThanOrEqual, node.Right.Left.Type);
        Assert.Equal("12", node.Right.Left.Span[1].Span.ToString());
    }

    [Theory]
    [InlineData("名前=\"\"", "名前", "=", NodeType.Equal, "\"\"")]
    [InlineData("名前=\"真鯛 𩸽😀 & 12\"", "名前", "=", NodeType.Equal, "\"真鯛 𩸽😀 & 12\"")]
    [InlineData("Fish~\"^𩸽+$\"", "Fish", "~", NodeType.Regex, "\"^𩸽+$\"")]
    public void ParsesDoubleQuotedStringValues(string source, string member, string op, NodeType comparison, string literal)
    {
        var node = Parse(source);

        Assert.Equal(NodeType.Member, node.Type);
        Assert.Equal(member, node.Span[0].Span.ToString());
        Assert.Equal(comparison, node.Left.Type);
        Assert.Equal(2, node.Left.Span.Length);
        Assert.Equal(op, node.Left.Span[0].Span.ToString());
        Assert.Equal(literal, node.Left.Span[1].Span.ToString());
    }

    [Fact]
    public void AndBindsMoreTightlyThanOr()
    {
        var node = Parse("A=1|B=2&C=3");
        Assert.Equal(NodeType.Or, node.Type);
        Assert.Equal(NodeType.Member, node.Left.Type);
        Assert.Equal(NodeType.And, node.Right.Type);
        Assert.Equal(NodeType.Member, node.Right.Left.Type);
        Assert.Equal(NodeType.Member, node.Right.Right.Type);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Age")]
    [InlineData("Age=")]
    [InlineData("Age=1&")]
    public void IncompleteExpressionsProduceNullNode(string source)
        => Assert.True(Parse(source).IsNull);

    [Theory]
    [InlineData("", ErrorCode.SyntaxMissingExpression, "")]
    [InlineData("()", ErrorCode.SyntaxMissingExpression, ")")]
    [InlineData("A=1&", ErrorCode.SyntaxMissingExpression, "&")]
    [InlineData("A=1|)", ErrorCode.SyntaxMissingExpression, ")")]
    [InlineData("A=1,", ErrorCode.SyntaxMissingExpression, ",")]
    [InlineData("Age", ErrorCode.SyntaxMissingOperator, "Age")]
    [InlineData("Age 12", ErrorCode.SyntaxMissingOperator, "12")]
    [InlineData("Age=", ErrorCode.SyntaxMissingOperand, "=")]
    [InlineData("Age=)", ErrorCode.SyntaxMissingOperand, ")")]
    [InlineData("Age=\"unfinished", ErrorCode.SyntaxUnterminatedString, "\"unfinished")]
    [InlineData("(Age=1", ErrorCode.SyntaxMissingClosingParenthesis, "1")]
    [InlineData("((Age=1)", ErrorCode.SyntaxMissingClosingParenthesis, ")")]
    [InlineData("Age=1)", ErrorCode.SyntaxUnexpectedToken, ")")]
    [InlineData("Age=1 Other=2", ErrorCode.SyntaxUnexpectedToken, "Other")]
    [InlineData("Age=@", ErrorCode.SyntaxUnexpectedToken, "@")]
    [InlineData("Age!1", ErrorCode.SyntaxUnexpectedToken, "!")]
    [InlineData("A=1|(B=2&C=)", ErrorCode.SyntaxMissingOperand, ")")]
    [InlineData("A(B(C=1&))", ErrorCode.SyntaxMissingExpression, ")")]
    [InlineData("A=1&(B=2|C=3 D=4)", ErrorCode.SyntaxMissingClosingParenthesis, "D")]
    public void InvalidExpressionsReportTokenRanges(string source, ErrorCode expected, string token)
    {
        var buffer = new TextBuffer();
        buffer.Reset(source);

        var (node, error) = Parser.Parse(buffer);

        Assert.True(node.IsNull);
        Assert.NotNull(error);
        Assert.Equal((int)expected, error.Code);
        var (start, length) = error.Span.GetOffsetAndLength(buffer.Tokens.Length);
        Assert.Equal(1, length);
        Assert.Equal(token, buffer.Tokens[start].Span.ToString());
    }

    [Theory]
    [InlineData("((A=1|B=2)&C=3)")]
    [InlineData("A(B=1,(C=2|D=3))")]
    [InlineData("A=1 ")]
    [InlineData("A=\"hello\"")]
    public void ValidNestedExpressionsHaveNoDiagnostic(string source)
    {
        var buffer = new TextBuffer();
        buffer.Reset(source);

        var (node, error) = Parser.Parse(buffer);

        Assert.False(node.IsNull);
        Assert.Null(error);
    }

    [Fact]
    public void RepeatedOperatorsRetainRightAssociativeTree()
    {
        var node = Parse("A=1|B=2|C=3");

        Assert.Equal(NodeType.Or, node.Type);
        Assert.Equal("A", node.Left.Span[0].Span.ToString());
        Assert.Equal(NodeType.Or, node.Right.Type);
        Assert.Equal("B", node.Right.Left.Span[0].Span.ToString());
        Assert.Equal("C", node.Right.Right.Span[0].Span.ToString());
    }

    [Fact]
    public void NestedParenthesesPreservePrecedenceAndMemberAccess()
    {
        var node = Parse("A(B=1|(C=2&D=3))");

        Assert.Equal(NodeType.Member, node.Type);
        Assert.Equal(NodeType.Or, node.Left.Type);
        Assert.Equal(NodeType.Member, node.Left.Left.Type);
        Assert.Equal(NodeType.And, node.Left.Right.Type);
        Assert.Equal(NodeType.Member, node.Left.Right.Left.Type);
        Assert.Equal(NodeType.Member, node.Left.Right.Right.Type);
    }
}
