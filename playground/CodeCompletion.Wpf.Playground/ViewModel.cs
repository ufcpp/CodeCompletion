using CodeCompletion.ViewModels;
using ObjectFilter.Completion;
using ObjectFilter.Reflection;
using System.Collections;

namespace CodeCompletion.Wpf.Playground;

public class ViewModelFactory
{
    public static ViewModel Create(IEnumerable itemsSource, ITypeProvider? typeProvider = null)
    {
        var lang = new LanguageModel(new(GetElementType(itemsSource), typeProvider ?? new DefaultTypeProvider()));
        var vm = new ViewModel(lang, itemsSource);

        vm.Refreshed += static vm =>
        {
            var buffer = vm.Texts;
            var (t, p) = buffer.GetPosition();
            System.Diagnostics.Debug.WriteLine($"""
cursor: {buffer.Cursor} token: {t} pos: {p}
candidates: {string.Join(", ", vm.Candidates.Select(x => x.Text))} (selected: {vm.SelectedCandidateIndex})

""");
        };

        vm.PropertyChanged += static (sender, e) =>
        {
            if (e.PropertyName == nameof(ViewModel.Error) && sender is ViewModel { Error: { } error } vm)
            {
                var tokens = vm.Texts.Tokens[error.Span];
                var token = tokens is [var first, ..] ? first.Span.ToString() : "";
                System.Diagnostics.Debug.WriteLine($"filter OFF, Error: {error}, Token: {token}, Message: {vm.Language.GetErrorMessage(error.Code)}");
            }
        };

        return vm;
    }

    private static Type GetElementType(object obj)
    {
        var t = obj.GetType();
        if (t.IsArray) return t.GetElementType()!;

        foreach (var i in t.GetInterfaces())
        {
            if (!i.IsGenericType) continue;

            var gt = i.GetGenericTypeDefinition();

            if (gt == typeof(IEnumerable<>)) return i.GetGenericArguments()[0];
        }

        throw new InvalidOperationException();
    }
}
