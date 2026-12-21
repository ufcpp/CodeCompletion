using CodeCompletion.Text;

namespace CodeCompletion.Completion;

public interface ICompletionContext
{
    CandidateList GetCandidates(ReadOnlySpan<char> previousToken, int tokenPosition);
    void Refresh(TextBuffer texts);

    /// <summary>
    /// 現在の入力からフィルターを生成する。入力エラーは結果の Error で返す。
    /// </summary>
    Result<Func<object?, bool>, Error> CreateFilter(TextBuffer texts);

    /// <summary>
    /// このコンテキストが返すエラーコードをメッセージに変換する。
    /// </summary>
    string GetErrorMessage(int code);
}
