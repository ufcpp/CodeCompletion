using CodeCompletion.Text;

namespace CodeCompletion.Completion;

/// <summary>
/// 補間、フィルターの固有実装。
/// </summary>
public interface ILanguageModel
{
    (int tokenIndex, CandidateList candidates) GetCandidates(TextBuffer texts);

    /// <summary>
    /// 現在の入力からフィルターを生成する。入力エラーは結果の Error で返す。
    /// </summary>
    Result<Func<object?, bool>, Error> CreateFilter(TextBuffer texts);

    /// <summary>
    /// このコンテキストが返すエラーコードをメッセージに変換する。
    /// </summary>
    string GetErrorMessage(int code);
}
