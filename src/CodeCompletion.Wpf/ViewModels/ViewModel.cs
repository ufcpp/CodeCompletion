using CodeCompletion.Completion;
using CodeCompletion.Text;
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;

namespace CodeCompletion.ViewModels;

public class ViewModel : INotifyPropertyChanged
{
    public IEnumerable ItemsSource { get; }
    public HistoryModel History { get; }

    public ViewModel(ILanguageModel language, IEnumerable itemsSource)
    {
        ItemsSource = itemsSource;
        History = new(language);
        FilteredItems = itemsSource;
    }

    public ILanguageModel Language => History.Completion.Language;
    public CompletionModel Completion => History.Completion;
    public TextBuffer Texts => Completion.Texts;

    public virtual void Refresh()
    {
        Error = Completion.Refresh();
        Description = Completion.Description;
        _candidates?.Invalidate();
        SelectedCandidateIndex = Completion.SelectedCandidateIndex;
        Refreshed?.Invoke(this);
    }

    public void ResetHistory(ReadOnlySpan<char> source)
    {
        History.ClearHistory();
        History.AddHistory(source);

        Refresh();
    }

    public event Action<ViewModel>? Refreshed;

    private string? _description;
    public string? Description
    {
        get => _description;
        set
        {
            if (_description != value)
            {
                _description = value;
                PropertyChanged?.Invoke(this, DescriptionChanged);
            }
        }
    }
    private static readonly PropertyChangedEventArgs DescriptionChanged = new(nameof(Description));

    private Wrap<Candidate>? _candidates;
    public IEnumerable<Candidate> Candidates => _candidates ??= new(Completion.Candidates);

    public int SelectedCandidateIndex
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                PropertyChanged?.Invoke(this, SelectedCandidateIndexChanged);
            }
        }
    }
    private static readonly PropertyChangedEventArgs SelectedCandidateIndexChanged = new(nameof(SelectedCandidateIndex));

    public IEnumerable FilteredItems
    {
        get;
        private set { field = value; PropertyChanged?.Invoke(this, FilteredItemsChanged); }
    }
    private static readonly PropertyChangedEventArgs FilteredItemsChanged = new(nameof(FilteredItems));

    /// <summary>
    /// 補完候補の更新やフィルター適用時のエラー。
    /// </summary>
    /// <remarks>
    /// エラーがある場合は <see cref="FilteredItems"/> は元の <see cref="ItemsSource"/> そのままになる。
    /// </remarks>
    public Error? Error
    {
        get;
        private set
        {
            field = value;
            PropertyChanged?.Invoke(this, ErrorChanged);
            PropertyChanged?.Invoke(this, ErrorMessageChanged);
        }
    }
    private static readonly PropertyChangedEventArgs ErrorChanged = new(nameof(Error));
    private static readonly PropertyChangedEventArgs ErrorMessageChanged = new(nameof(ErrorMessage));

    /// <summary>
    /// <see cref="Error"/> の表示用メッセージ。エラーがなければ null。
    /// </summary>
    public string? ErrorMessage => Error is { } error ? Language.GetErrorMessage(error.Code) : null;

    /// <summary>
    /// <paramref name="tokenIndex"/> 番目のトークンが <see cref="Error"/> の範囲に含まれるか。
    /// エラーの範囲が空 (位置不明) の場合は全トークンをエラー扱い。
    /// </summary>
    public bool IsErrorToken(int tokenIndex)
    {
        if (Error is not { } error) return false;

        var (offset, length) = error.Span.GetOffsetAndLength(Texts.Tokens.Length);
        if (length == 0) return true;
        return offset <= tokenIndex && tokenIndex < offset + length;
    }

    public void Filter()
    {
        var (items, error) = ApplyFilter(ItemsSource);
        FilteredItems = items;
        Error = error;
        History.Save();
    }

    /// <summary>
    /// 現在の入力でフィルターを適用した結果を返す。状態は書き換えない。
    /// エラー時は元の <paramref name="itemsSource"/> とエラーを返す。
    /// </summary>
    protected virtual (IEnumerable Items, Error? Error) ApplyFilter(IEnumerable itemsSource)
    {
        var result = Language.CreateFilter(Texts);
        if (result.Value is { } predicate)
        {
            return (itemsSource.Cast<object?>().Where(predicate).ToList(), null);
        }
        if (result.Error is { } error)
        {
            return (itemsSource, error);
        }
        throw new System.Runtime.CompilerServices.SwitchExpressionException();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public void Reset(ReadOnlySpan<char> source)
    {
        History.AddHistory(source);
        Refresh();
        PropertyChanged?.Invoke(this, TextsChanged);
    }

    private static readonly PropertyChangedEventArgs TextsChanged = new(nameof(Texts));
}

class Wrap<T>(IEnumerable<T> inner) : IEnumerable<T>, INotifyCollectionChanged
{
    public IEnumerator<T> GetEnumerator() => inner.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)inner).GetEnumerator();

    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    private static readonly NotifyCollectionChangedEventArgs _reset = new(NotifyCollectionChangedAction.Reset);

    public void Invalidate() => CollectionChanged?.Invoke(this, _reset);
}

