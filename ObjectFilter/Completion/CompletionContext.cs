using CodeCompletion;
using CodeCompletion.Completion;
using CodeCompletion.Text;
using ObjectFilter.Emit;
using ObjectFilter.Reflection;
using ObjectFilter.Syntax;

namespace ObjectFilter.Completion;

public class CompletionContext(TypeInfo root) : ICompletionContext
{
    public TypeInfo Root { get; } = root;

    private readonly PropertyHierarchy _propertyInfo = new();

    public (int tokenIndex, CandidateList candidates) GetCandidates(TextBuffer texts)
    {
        _propertyInfo.Refresh(texts, Root);

        var (tokenIndex, _) = texts.GetPosition();
        var previousToken = tokenIndex == 0 ? "" : texts.Tokens[tokenIndex - 1].Span;

        return (tokenIndex, Candidates.GetCandidates(previousToken, _propertyInfo[tokenIndex]));
    }

    public Result<Func<object?, bool>, Error> CreateFilter(TextBuffer texts)
    {
        var node = Parser.Parse(texts);
        if (node.IsNull) return ErrorExtensions.UnknownSyntaxError;

        return Emitter.Emit(node, Root)!;
    }

    public string GetErrorMessage(int code) => ((ErrorCode)code).ToString();
}
