using CodeCompletion.Text;
using ObjectFilter.Completion;
using ObjectFilter.Reflection;

namespace ObjectFilter.Tests;

public class FilterTests
{
    public sealed record Person(string Name, int Age, int[] Scores);

    private static CodeCompletion.Result<Func<object?, bool>, CodeCompletion.Error> Create(string expression)
    {
        var buffer = new TextBuffer();
        buffer.Reset(expression);
        return new LanguageModel(new(typeof(Person), new DefaultTypeProvider())).CreateFilter(buffer);
    }

    [Theory]
    [InlineData("Age>=18", "Ada", 18, true)]
    [InlineData("Age>=18", "Ada", 17, false)]
    [InlineData("Name=\"Ada\"", "Ada", 42, true)]
    [InlineData("Name=\"Ada\"", "Bob", 42, false)]
    [InlineData("Age>=18&Name=\"Ada\"", "Ada", 20, true)]
    [InlineData("Age>=18&Name=\"Ada\"", "Ada", 17, false)]
    [InlineData("Age<18|Name=\"Ada\"", "Bob", 17, true)]
    [InlineData("Age<18|Name=\"Ada\"", "Bob", 20, false)]
    public void FilterEvaluatesPerson(string expression, string name, int age, bool expected)
    {
        var result = Create(expression);
        Assert.True(result.IsValue, result.Error?.ToString());
        Assert.Equal(expected, result.Value!(new Person(name, age, [])));
        Assert.False(result.Value(null));
    }

    [Theory]
    [InlineData("Missing=1", ErrorCode.PropertyNotFound)]
    [InlineData("Age=abc", ErrorCode.InvalidOperand)]
    [InlineData("Name~\"[\"", ErrorCode.InvalidRegex)]
    [InlineData("Age=", ErrorCode.SyntaxMissingOperand)]
    public void InvalidExpressionsReturnSpecificErrors(string expression, ErrorCode expected)
    {
        var result = Create(expression);
        Assert.True(result.IsError);
        Assert.Null(result.Value);
        Assert.Equal((int)expected, result.Error!.Code);
    }

    [Theory]
    [InlineData("Missing=1", ErrorCode.PropertyNotFound, "Missing")]
    [InlineData("Age=abc", ErrorCode.InvalidOperand, "abc")]
    [InlineData("Name~\"[\"", ErrorCode.InvalidRegex, "\"[\"")]
    [InlineData("Age=", ErrorCode.SyntaxMissingOperand, "=")]
    [InlineData("(Age=1", ErrorCode.SyntaxMissingClosingParenthesis, "1")]
    [InlineData("Age=1)", ErrorCode.SyntaxUnexpectedToken, ")")]
    public void ErrorsIdentifyOffendingToken(string expression, ErrorCode expected, string token)
    {
        var buffer = new TextBuffer();
        buffer.Reset(expression);
        var language = new LanguageModel(new(typeof(Person), new DefaultTypeProvider()));

        var result = language.CreateFilter(buffer);

        Assert.NotNull(result.Error);
        Assert.Equal((int)expected, result.Error.Code);
        var (start, length) = result.Error.Span.GetOffsetAndLength(buffer.Tokens.Length);
        Assert.Equal(1, length);
        Assert.Equal(token, buffer.Tokens[start].Span.ToString());
        Assert.NotEqual(expected.ToString(), language.GetErrorMessage(result.Error.Code));
    }

    [Fact]
    public void ArrayPredicateMatchesAnyElement()
    {
        var result = Create("Scores>5");
        Assert.True(result.IsValue, result.Error?.ToString());
        Assert.True(result.Value!(new Person("A", 1, [1, 6])));
        Assert.False(result.Value(new Person("B", 1, [1, 5])));
        Assert.False(result.Value(new Person("C", 1, [])));
    }
}
