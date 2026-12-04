using System.ComponentModel;

namespace WPF_Premium.Controls;

public readonly record struct TableSortDescription(string ColumnName, ListSortDirection Direction);

public sealed record TableDataQuery(
    int Offset,
    int PageSize,
    string SearchText,
    string? ContinuationToken,
    IReadOnlyList<string> SearchableColumns,
    IReadOnlyList<TableSortDescription> Sorts,
    IReadOnlyDictionary<string, object?> Filters);

public sealed class TableDataPage(
    IReadOnlyList<object> items,
    bool hasMore,
    long? totalCount = null,
    string? continuationToken = null)
{
    public IReadOnlyList<object> Items { get; } = items ?? throw new ArgumentNullException(nameof(items));
    public bool HasMore { get; } = hasMore;
    public long? TotalCount { get; } = totalCount;
    public string? ContinuationToken { get; } = continuationToken;
}

public interface ITableDataSource
{
    Task<TableDataPage> LoadPageAsync(TableDataQuery query, CancellationToken cancellationToken);
}

public sealed class TablePageLoadedEventArgs(int loadedItemCount, long? totalCount, bool hasMore) : EventArgs
{
    public int LoadedItemCount { get; } = loadedItemCount;
    public long? TotalCount { get; } = totalCount;
    public bool HasMore { get; } = hasMore;
}

public sealed class TableLoadFailedEventArgs(Exception exception) : EventArgs
{
    public Exception Exception { get; } = exception;
}
