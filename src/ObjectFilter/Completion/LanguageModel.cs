using CodeCompletion;
using CodeCompletion.Completion;
using CodeCompletion.Text;
using ObjectFilter.Emit;
using ObjectFilter.Reflection;
using ObjectFilter.Syntax;

namespace ObjectFilter.Completion;

public class LanguageModel(TypeInfo root) : ILanguageModel
{
    public TypeInfo Root { get; } = root;

    private readonly PropertyHierarchy _propertyInfo = new();

    public Result<CandidateList, Error> GetCandidates(TextBuffer texts)
    {
        var (tokenIndex, _) = texts.GetPosition();
        if (_propertyInfo.Refresh(texts, Root, tokenIndex) is { } error)
            return error;

        var previousToken = tokenIndex == 0 ? "" : texts.Tokens[tokenIndex - 1].Span;
        return Candidates.GetCandidates(previousToken, _propertyInfo[tokenIndex]);
    }

    public Result<Func<object?, bool>, Error> CreateFilter(TextBuffer texts)
    {
        var (node, error) = Parser.Parse(texts);
        if (error is not null) return error;

        return Emitter.Emit(node, Root);
    }

    public string GetErrorMessage(int code) => (ErrorCode)code switch
    {
        ErrorCode.PropertyNotFound => "プロパティが見つかりません。",
        ErrorCode.InvalidIntrinsic => "この型では使用できない組み込み演算です。",
        ErrorCode.InvalidOperator => "この型では使用できない演算子です。",
        ErrorCode.InvalidOperand => "値が正しくありません。",
        ErrorCode.UnsupportedType => "この型はサポートされていません。",
        ErrorCode.InvalidRegex => "正規表現が正しくありません。",
        ErrorCode.SyntaxMissingExpression => "式が必要です。",
        ErrorCode.SyntaxMissingOperator => "比較演算子が必要です。",
        ErrorCode.SyntaxMissingOperand => "比較する値が必要です。",
        ErrorCode.SyntaxMissingClosingParenthesis => "閉じ括弧 ')' が必要です。",
        ErrorCode.SyntaxUnexpectedToken => "予期しないトークンがあります。",
        ErrorCode.SyntaxUnterminatedString => "文字列の閉じ引用符が必要です。",
        _ => $"不明なエラー (コード: {code})。",
    };
}
