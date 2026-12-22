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

    protected ILanguageModel Language => History.Completion.Language;
    public CompletionModel Completion => History.Completion;
    public TextBuffer Texts => Completion.Texts;

    public virtual void Refresh()
    {
        FilterError = null;
        Completion.Refresh();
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
    /// 最後にフィルターを適用したときのエラー。エラー時は元の ItemsSource を表示する。
    /// エラーの範囲はフィルター適用時の入力に対応するので、その後テキストが編集されたら null に戻る。
    /// </summary>
    public Error? FilterError
    {
        get;
        private set
        {
            field = value;
            PropertyChanged?.Invoke(this, FilterErrorChanged);
            PropertyChanged?.Invoke(this, FilterErrorMessageChanged);
        }
    }
    private static readonly PropertyChangedEventArgs FilterErrorChanged = new(nameof(FilterError));
    private static readonly PropertyChangedEventArgs FilterErrorMessageChanged = new(nameof(FilterErrorMessage));

    /// <summary>
    /// <see cref="FilterError"/> の表示用メッセージ。エラーがなければ null。
    /// </summary>
    public string? FilterErrorMessage => FilterError is { } error ? Language.GetErrorMessage(error.Code) : null;

    /// <summary>
    /// <paramref name="token"/> 番目のトークンが <see cref="FilterError"/> の範囲に含まれるか。
    /// エラーの範囲が空 (位置不明) の場合は全トークンをエラー扱い。
    /// </summary>
    public bool IsErrorToken(int token)
    {
        if (FilterError is not { } error) return false;

        var (offset, length) = error.Span.GetOffsetAndLength(Texts.Tokens.Length);
        if (length == 0) return true;
        return offset <= token && token < offset + length;
    }

    public void Filter()
    {
        var (items, error) = ApplyFilter(ItemsSource);
        FilteredItems = items;
        FilterError = error;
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

