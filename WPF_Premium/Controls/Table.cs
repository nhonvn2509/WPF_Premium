using System.Collections;
using System.Collections.Specialized;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;

namespace WPF_Premium.Controls;

public sealed class Table : DataGrid
{
    private const double PrefetchViewportCount = 1;

    private readonly ServerItemsCollection _serverItems = [];
    private CancellationTokenSource? _activeLoad;
    private object? _itemsSourceBeforeServerMode;
    private string? _sortColumn;
    private ListSortDirection _sortDirection = ListSortDirection.Ascending;
    private int _loadedItemCount;
    private long? _totalItems;
    private string? _continuationToken;
    private bool _hasMoreItems = true;
    private bool _isLoading;
    private bool _externalHasMore = true;
    private int _loadVersion;
    private Func<CancellationToken, Task<bool>>? _incrementalLoadHandler;
    private INotifyCollectionChanged? _observedItemsSource;

    public static readonly DependencyProperty ServerDataSourceProperty =
        DependencyProperty.Register(
            nameof(ServerDataSource),
            typeof(ITableDataSource),
            typeof(Table),
            new PropertyMetadata(null, OnServerDataSourceChanged));

    public static readonly DependencyProperty PageSizeProperty =
        DependencyProperty.Register(
            nameof(PageSize),
            typeof(int),
            typeof(Table),
            new PropertyMetadata(100, OnPageSizeChanged, CoercePageSize));

    public static readonly DependencyProperty SearchTextProperty =
        DependencyProperty.Register(
            nameof(SearchText),
            typeof(string),
            typeof(Table),
            new PropertyMetadata(string.Empty));

    public ObservableCollection<string> SearchableColumns { get; } = [];
    public ObservableCollection<string> SortableColumns { get; } = [];
    public IDictionary<string, object?> QueryParameters { get; set; } =
        new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

    public Table()
    {
        AutoGenerateColumns = false;
        CanUserAddRows = false;
        RowHeaderWidth = 0;
        HeadersVisibility = DataGridHeadersVisibility.Column;
        GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;
        CanUserResizeRows = false;
        EnableRowVirtualization = true;
        EnableColumnVirtualization = true;
        VirtualizingPanel.SetIsVirtualizing(this, true);
        VirtualizingPanel.SetVirtualizationMode(this, VirtualizationMode.Recycling);
        ScrollViewer.SetCanContentScroll(this, true);

        Sorting += Table_Sorting;
        AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(Table_ScrollChanged));
        Loaded += Table_Loaded;
        Unloaded += Table_Unloaded;
    }

    public ITableDataSource? ServerDataSource
    {
        get => (ITableDataSource?)GetValue(ServerDataSourceProperty);
        set => SetValue(ServerDataSourceProperty, value);
    }

    public int PageSize
    {
        get => (int)GetValue(PageSizeProperty);
        set => SetValue(PageSizeProperty, value);
    }

    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    public int LoadedItemCount => _loadedItemCount;
    public long? TotalItems => _totalItems;
    public bool HasMoreItems => ServerDataSource is not null ? _hasMoreItems : _externalHasMore;

    public Func<CancellationToken, Task<bool>>? IncrementalLoadHandler
    {
        get => _incrementalLoadHandler;
        set
        {
            if (ReferenceEquals(_incrementalLoadHandler, value))
            {
                return;
            }
            if (value is not null && ServerDataSource is not null)
            {
                throw new InvalidOperationException(
                    "IncrementalLoadHandler cannot be set while ServerDataSource is active.");
            }

            _activeLoad?.Cancel();
            _activeLoad = null;
            _loadVersion++;
            _isLoading = false;
            _incrementalLoadHandler = value;
            _externalHasMore = true;
        }
    }

    public event EventHandler<TablePageLoadedEventArgs>? PageLoaded;
    public event EventHandler<TableLoadFailedEventArgs>? LoadFailed;

    protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
    {
        base.OnItemsSourceChanged(oldValue, newValue);
        if (_observedItemsSource is not null)
        {
            _observedItemsSource.CollectionChanged -= ItemsSource_CollectionChanged;
        }

        _observedItemsSource = newValue as INotifyCollectionChanged;
        if (_observedItemsSource is not null)
        {
            _observedItemsSource.CollectionChanged += ItemsSource_CollectionChanged;
        }

        if (ServerDataSource is null && IncrementalLoadHandler is not null)
        {
            ResetExternalLoadState();
        }
    }

    private void ItemsSource_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset &&
            ServerDataSource is null &&
            IncrementalLoadHandler is not null)
        {
            ResetExternalLoadState();
        }
    }

    private void ResetExternalLoadState()
    {
        _activeLoad?.Cancel();
        _activeLoad = null;
        _loadVersion++;
        _isLoading = false;
        _externalHasMore = true;
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (ServerDataSource is null)
        {
            throw new InvalidOperationException("ServerDataSource must be configured before refreshing the table.");
        }

        _activeLoad?.Cancel();
        _loadVersion++;
        _serverItems.Clear();
        _loadedItemCount = 0;
        _totalItems = null;
        _continuationToken = null;
        _hasMoreItems = true;
        _isLoading = false;
        await LoadServerPageAsync(append: false, cancellationToken);
    }

    public async Task LoadMoreIfNeededAsync(CancellationToken cancellationToken = default)
    {
        if (!IsLoaded)
        {
            return;
        }

        var scrollViewer = FindVisualChild<ScrollViewer>(this);
        if (scrollViewer is null || !IsWithinPrefetchRange(scrollViewer))
        {
            return;
        }

        await RequestMoreAsync(cancellationToken);
    }

    private static object CoercePageSize(DependencyObject d, object baseValue) =>
        Math.Clamp((int)baseValue, 1, 1000);

    private static void OnPageSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (Table)d;
        if (table.IsLoaded && table.ServerDataSource is not null)
        {
            _ = table.RefreshAsync();
        }
    }

    private static void OnServerDataSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = (Table)d;
        table._activeLoad?.Cancel();
        table._loadVersion++;
        table._isLoading = false;

        if (e.NewValue is null)
        {
            if (ReferenceEquals(table.ItemsSource, table._serverItems))
            {
                table.SetCurrentValue(ItemsSourceProperty, table._itemsSourceBeforeServerMode);
            }

            table._itemsSourceBeforeServerMode = null;
            table._serverItems.Clear();
            table._loadedItemCount = 0;
            table._totalItems = null;
            table._continuationToken = null;
            table._hasMoreItems = true;
            return;
        }

        if (BindingOperations.IsDataBound(table, ItemsSourceProperty) ||
            table.ItemsSource is not null && !ReferenceEquals(table.ItemsSource, table._serverItems))
        {
            throw new InvalidOperationException(
                "ItemsSource and ServerDataSource cannot both be set. Bind ItemsSource for externally managed data, or use ServerDataSource for provider-managed data.");
        }
        if (table.IncrementalLoadHandler is not null)
        {
            throw new InvalidOperationException(
                "IncrementalLoadHandler and ServerDataSource are mutually exclusive.");
        }

        if (!ReferenceEquals(table.ItemsSource, table._serverItems))
        {
            table._itemsSourceBeforeServerMode = table.ItemsSource;
        }
        table.SetCurrentValue(ItemsSourceProperty, table._serverItems);
        table._serverItems.Clear();
        table._loadedItemCount = 0;
        table._totalItems = null;
        table._continuationToken = null;
        table._hasMoreItems = true;
        if (table.IsLoaded)
        {
            _ = table.RefreshAsync();
        }
    }

    private void Table_Loaded(object sender, RoutedEventArgs e)
    {
        if (ServerDataSource is not null && _loadedItemCount == 0 && !_isLoading)
        {
            _ = RefreshAsync();
        }
    }

    private void Table_Unloaded(object sender, RoutedEventArgs e)
    {
        _activeLoad?.Cancel();
        _loadVersion++;
        _isLoading = false;
    }

    private void Table_Sorting(object? sender, DataGridSortingEventArgs e)
    {
        if (ServerDataSource is null)
        {
            return;
        }

        e.Handled = true;
        var columnName = e.Column.SortMemberPath;
        if (string.IsNullOrWhiteSpace(columnName))
        {
            LoadFailed?.Invoke(this, new TableLoadFailedEventArgs(
                new InvalidOperationException("A server-sorted column must define SortMemberPath.")));
            return;
        }
        if (SortableColumns.Count > 0 &&
            !SortableColumns.Contains(columnName, StringComparer.OrdinalIgnoreCase))
        {
            LoadFailed?.Invoke(this, new TableLoadFailedEventArgs(
                new InvalidOperationException($"Column '{columnName}' is not included in SortableColumns.")));
            return;
        }

        foreach (var column in Columns)
        {
            column.SortDirection = null;
        }

        _sortDirection = string.Equals(_sortColumn, columnName, StringComparison.OrdinalIgnoreCase) &&
                         _sortDirection == ListSortDirection.Ascending
            ? ListSortDirection.Descending
            : ListSortDirection.Ascending;
        _sortColumn = columnName;
        e.Column.SortDirection = _sortDirection;
        _ = RefreshAsync();
    }

    private void Table_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.VerticalChange > 0 &&
            e.OriginalSource is ScrollViewer scrollViewer &&
            IsWithinPrefetchRange(scrollViewer))
        {
            _ = RequestMoreAsync(CancellationToken.None);
        }
    }

    private static bool IsWithinPrefetchRange(ScrollViewer scrollViewer)
    {
        var remaining = scrollViewer.ExtentHeight -
                        (scrollViewer.VerticalOffset + scrollViewer.ViewportHeight);
        return remaining <= Math.Max(5, scrollViewer.ViewportHeight * PrefetchViewportCount);
    }

    private async Task RequestMoreAsync(CancellationToken cancellationToken)
    {
        if (_isLoading)
        {
            return;
        }

        if (ServerDataSource is not null)
        {
            if (_hasMoreItems)
            {
                await LoadServerPageAsync(append: true, cancellationToken);
            }

            return;
        }

        if (IncrementalLoadHandler is null || !_externalHasMore)
        {
            return;
        }

        var handler = IncrementalLoadHandler;
        if (handler is null)
        {
            return;
        }

        var version = _loadVersion;
        var loadCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _activeLoad = loadCancellation;
        _isLoading = true;
        var itemCountBeforeLoad = Items.Count;
        var checkForMoreRows = false;
        try
        {
            var hasMore = await handler(loadCancellation.Token);
            if (version != _loadVersion)
            {
                return;
            }

            _externalHasMore = hasMore;
            PageLoaded?.Invoke(this, new TablePageLoadedEventArgs(
                Items.Count,
                null,
                _externalHasMore));
            checkForMoreRows = _externalHasMore && Items.Count > itemCountBeforeLoad;
        }
        catch (OperationCanceledException) when (loadCancellation.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            if (version == _loadVersion)
            {
                LoadFailed?.Invoke(this, new TableLoadFailedEventArgs(exception));
            }
        }
        finally
        {
            if (ReferenceEquals(_activeLoad, loadCancellation))
            {
                _activeLoad = null;
                _isLoading = false;
            }

            loadCancellation.Dispose();
        }

        if (checkForMoreRows)
        {
            QueueViewportCheck();
        }
    }

    private async Task LoadServerPageAsync(bool append, CancellationToken cancellationToken)
    {
        if (_isLoading || ServerDataSource is null)
        {
            return;
        }

        var version = _loadVersion;
        var loadCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _activeLoad = loadCancellation;
        _isLoading = true;
        var checkForMoreRows = false;
        try
        {
            var sorts = _sortColumn is null
                ? Array.Empty<TableSortDescription>()
                : [new TableSortDescription(_sortColumn, _sortDirection)];
            var query = new TableDataQuery(
                append ? _loadedItemCount : 0,
                PageSize,
                SearchText,
                append ? _continuationToken : null,
                SearchableColumns.ToArray(),
                sorts,
                new Dictionary<string, object?>(QueryParameters, StringComparer.OrdinalIgnoreCase));
            var page = await ServerDataSource.LoadPageAsync(query, loadCancellation.Token);
            if (version != _loadVersion)
            {
                return;
            }

            if (page.Items.Count > PageSize)
            {
                throw new InvalidOperationException(
                    $"The data source returned {page.Items.Count} rows for a page size of {PageSize}.");
            }
            if (page.Items.Count == 0 && page.HasMore)
            {
                throw new InvalidOperationException("The data source cannot report more rows when the returned page is empty.");
            }

            _serverItems.AddRange(page.Items);

            _loadedItemCount = _serverItems.Count;
            _totalItems = page.TotalCount;
            _continuationToken = page.ContinuationToken;
            _hasMoreItems = page.HasMore;
            checkForMoreRows = _hasMoreItems && page.Items.Count > 0;
            PageLoaded?.Invoke(this, new TablePageLoadedEventArgs(
                _loadedItemCount,
                _totalItems,
                _hasMoreItems));
        }
        catch (OperationCanceledException) when (loadCancellation.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            if (version == _loadVersion)
            {
                LoadFailed?.Invoke(this, new TableLoadFailedEventArgs(exception));
            }
        }
        finally
        {
            if (ReferenceEquals(_activeLoad, loadCancellation))
            {
                _activeLoad = null;
                _isLoading = false;
            }

            loadCancellation.Dispose();
        }

        if (checkForMoreRows)
        {
            QueueViewportCheck();
        }
    }

    private void QueueViewportCheck() =>
        Dispatcher.BeginInvoke(
            DispatcherPriority.Background,
            new Action(() =>
            {
                if (IsLoaded)
                {
                    _ = LoadMoreIfNeededAsync();
                }
            }));

    private sealed class ServerItemsCollection : ObservableCollection<object>
    {
        public void AddRange(IReadOnlyList<object> items)
        {
            if (items.Count == 0)
            {
                return;
            }

            foreach (var item in items)
            {
                Items.Add(item);
            }

            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
            OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }

    private static T? FindVisualChild<T>(DependencyObject parent)
        where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match)
            {
                return match;
            }

            if (FindVisualChild<T>(child) is { } descendant)
            {
                return descendant;
            }
        }

        return null;
    }
}
