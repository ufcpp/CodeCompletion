using CodeCompletion.Text;
using ObjectFilter.Syntax;

namespace ObjectFilter.Tests;

public class ParserTests
{
    private static Node Parse(string source)
    {
        var buffer = new TextBuffer();
        buffer.Reset(source);
        return Parser.Parse(buffer);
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
}
