using CodeCompletion.Completion;
using CodeCompletion.Text;
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;

namespace CodeCompletion.ViewModels;

public class ViewModel<TCompletionContext>(TCompletionContext context, IEnumerable itemsSource) : ViewModel(context, itemsSource)
    where TCompletionContext : ICompletionContext
{
    new protected TCompletionContext Context => (TCompletionContext)base.Context;
}

public class ViewModel : INotifyPropertyChanged
{
    public IEnumerable ItemsSource { get; }
    protected ICompletionContext Context { get; }
    public HistoryModel History { get; }

    public ViewModel(ICompletionContext context, IEnumerable itemsSource)
    {
        ItemsSource = itemsSource;
        Context = context;
        History = new(Context);
        _filteredItems = itemsSource;
    }

    public CompletionModel Completion => History.Completion;
    public TextBuffer Texts => Completion.Texts;

    public virtual void Refresh()
    {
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

    private int _index;
    public int SelectedCandidateIndex
    {
        get => _index;
        set
        {
            if (_index != value)
            {
                _index = value;
                PropertyChanged?.Invoke(this, SelectedCandidateIndexChanged);
            }
        }
    }
    private static readonly PropertyChangedEventArgs SelectedCandidateIndexChanged = new(nameof(SelectedCandidateIndex));

    public bool Complete() => Completion.Complete();
    public void NextCandidate() => Completion.Next();
    public void PrevCandidate() => Completion.Prev();

    public void NextHistory() => History.Next();
    public void PrevHistory() => History.Prev();

    private IEnumerable _filteredItems;
    public IEnumerable FilteredItems
    {
        get => _filteredItems;
        private set { _filteredItems = value; PropertyChanged?.Invoke(this, FilteredItemsChanged); }
    }
    private static readonly PropertyChangedEventArgs FilteredItemsChanged = new(nameof(FilteredItems));

    private Error? _filterError;
    /// <summary>
    /// 最後にフィルターを適用したときのエラー。エラー時は元の ItemsSource を表示する。
    /// エラーの範囲はフィルター適用時の入力に対応し、その後の編集には追従しない。
    /// </summary>
    public Error? FilterError
    {
        get => _filterError;
        private set { _filterError = value; PropertyChanged?.Invoke(this, FilterErrorChanged); }
    }
    private static readonly PropertyChangedEventArgs FilterErrorChanged = new(nameof(FilterError));

    public void Filter()
    {
        FilteredItems = Filter(ItemsSource);
        History.Save();
    }

    protected virtual IEnumerable Filter(IEnumerable itemsSource)
    {
        var result = Context.CreateFilter(Texts);
        if (result.Value is { } predicate)
        {
            var filteredItems = itemsSource.Cast<object?>().Where(predicate).ToList();
            FilterError = null;
            return filteredItems;
        }
        if (result.Error is { } error)
        {
            FilterError = error;
            return itemsSource;
        }
        throw new InvalidOperationException("The filter context returned an invalid result.");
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

