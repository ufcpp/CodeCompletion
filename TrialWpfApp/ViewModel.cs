using ObjectFilter.Completion;
using ObjectFilter.Reflection;
using System.Collections;

namespace TrialWpfApp;

public class ViewModel(IEnumerable itemsSource, ITypeProvider? typeProvider = null)
    : CodeCompletion.ViewModels.ViewModel<CompletionContext>(new(new(GetElementType(itemsSource), typeProvider ?? new DefaultTypeProvider())), itemsSource)
{
    private static Type GetElementType(object obj)
    {
        var t = obj.GetType();
        if (t.IsArray) return t.GetElementType()!;

        foreach (var i in t.GetInterfaces())
        {
            if (!i.IsGenericType) continue;

            var gt = t.GetGenericTypeDefinition();

            if (gt == typeof(IEnumerable<>)) return i.GetGenericArguments()[0];
        }

        throw new InvalidOperationException();
    }

    public override void Refresh()
    {
        base.Refresh();
        ShowDiag();
    }

    private void ShowDiag()
    {
        var buffer = Texts;
        var (t, p) = buffer.GetPosition();
        System.Diagnostics.Debug.WriteLine($"""
cursor: {buffer.Cursor} token: {t} pos: {p}
candidates: {string.Join(", ", Candidates.Select(x => x.Text))} (selected: {SelectedCandidateIndex})

""");
    }

    protected override (IEnumerable Items, CodeCompletion.Error? Error) ApplyFilter(IEnumerable itemsSource)
    {
        var result = base.ApplyFilter(itemsSource);
        if (result.Error is { } error)
        {
            var tokens = Texts.Tokens[error.Span];
            var token = tokens is [var first, ..] ? first.Span.ToString() : "";
            System.Diagnostics.Debug.WriteLine($"filter OFF, Error: {error}, Token: {token}, Message: {Context.GetErrorMessage(error.Code)}");
        }
        else
        {
            System.Diagnostics.Debug.WriteLine("filter ON");
        }
        return result;
    }
}
