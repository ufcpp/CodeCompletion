using CodeCompletion.Completion;
using CodeCompletion.Text;

namespace CodeCompletion.Tests;

internal sealed class Language(CandidateList candidates) : ILanguageModel
{
    public (int tokenIndex, CandidateList candidates) GetCandidates(TextBuffer texts)
        => (texts.GetPosition().token, candidates);
    public Result<Func<object?, bool>, Error> CreateFilter(TextBuffer texts) => new Func<object?, bool>(_ => true);
    public string GetErrorMessage(int code) => code.ToString();
}
