using System.Diagnostics;
using CharaRealExtension.Models;
using CharaRealExtension.Services;
using CharaRealExtension.Services.ResultStore;
using CharaRealExtension.Wpf.Data;
using CharaRealExtension.Wpf.Services;

namespace CharaRealExtension.Wpf.ViewModels;

public sealed partial class ResultsViewModel
{
    private static readonly TimeSpan SearchDelay =
        TimeSpan.FromMilliseconds(300);

    private IResultStore? _store;
    private Task _refreshTask = Task.CompletedTask;
    private bool _refreshRequested;
    private bool _keepPosition = true;
    private long _nextAutoRefresh;
    private int _searchVersion;

    public void Attach(IResultStore store)
    {
        _store = store;
        _nextAutoRefresh = 0;
        SetTotal(0);
    }

    /// <summary>
    /// Отключает хранилище и дожидается активных запросов к нему.
    /// </summary>
    public async Task DetachAsync()
    {
        _store = null;
        _refreshRequested = false;
        CloseDetails();
        await _refreshTask;
        await Rows.ClearAsync();
        SetTotal(0);
    }

    /// <summary>Учитывает новые записи во время сканирования.</summary>
    public void OnCommitted(long total)
    {
        if (total == _totalCount)
        {
            return;
        }

        SetTotal(total);

        if (_refreshTask.IsCompleted &&
            Environment.TickCount64 >= _nextAutoRefresh)
        {
            RequestRefresh(keepPosition: true);
        }
    }

    public Task RefreshFinalAsync(long total)
    {
        SetTotal(total);
        RequestRefresh(keepPosition: true);
        return _refreshTask;
    }

    public void ToggleSort(ResultSortColumn column)
    {
        var ascending = SortColumn == column
            ? !SortAscending
            : column != ResultSortColumn.Size;

        SetSort(column, ascending);
    }

    private void SetSort(ResultSortColumn column, bool ascending)
    {
        SortColumn = column;
        SortAscending = ascending;
        SortChanged?.Invoke(this, EventArgs.Empty);
        RequestRefresh();
    }

    private async Task RefreshAfterDelayAsync()
    {
        var version = ++_searchVersion;
        await Task.Delay(SearchDelay);

        if (version == _searchVersion)
        {
            RequestRefresh();
        }
    }

    private void RequestRefresh(bool keepPosition = false)
    {
        if (!keepPosition)
        {
            CloseDetails();
        }

        if (_store is null)
        {
            return;
        }

        _refreshRequested = true;
        _keepPosition &= keepPosition;

        if (_refreshTask.IsCompleted)
        {
            _refreshTask = RefreshAsync();
        }
    }

    private async Task RefreshAsync()
    {
        IsLoading = true;

        try
        {
            while (_refreshRequested && _store is { } store)
            {
                var keepPosition = _keepPosition;
                _refreshRequested = false;
                _keepPosition = true;

                var started = Stopwatch.GetTimestamp();

                await Rows.ReloadAsync(store, CreateQuery(), keepPosition);

                // На больших базах запрос занимает заметное время.
                // Автообновление не должно отнимать диск у сканера.
                var elapsed = Stopwatch.GetElapsedTime(started);
                _nextAutoRefresh = Environment.TickCount64 +
                    Math.Max(500, (long)(elapsed.TotalMilliseconds * 4));

                ErrorText = string.Empty;
                OnPropertyChanged(nameof(CountText));
                RestoreSelection();

                if (!keepPosition)
                {
                    PositionReset?.Invoke(this, EventArgs.Empty);
                }
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            ErrorText = $"Не удалось прочитать результаты: {exception.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void RestoreSelection()
    {
        _selectedRow = _detailsId is { } id ? Rows.FindLoaded(id) : null;
        OnPropertyChanged(nameof(SelectedRow));
    }

    private void UpdateDetails()
    {
        // Пока страница не загружена, остаются прежние детали.
        if (_selectedRow?.Stored is { } stored)
        {
            SetDetails(stored);
        }
    }

    private void CloseDetails()
    {
        _selectedRow = null;
        OnPropertyChanged(nameof(SelectedRow));
        SetDetails(null);
    }

    private void SetDetails(StoredFileScanResult? stored)
    {
        if (stored?.Id == _detailsId)
        {
            return;
        }

        _detailsId = stored?.Id;

        if (stored is not null)
        {
            DetailsTitle = stored.Result.FileName;
            DetailsText = ResultText.BuildDetails(stored.Result);
        }

        OnPropertyChanged(nameof(HasDetails));
    }

    private void SetTotal(long total)
    {
        _totalCount = total;
        OnPropertyChanged(nameof(CountText));
    }

    private ResultQuery CreateQuery() =>
        new()
        {
            SearchField = _searchField.Value,
            SearchText = _searchText,
            StatusFilter = _statusFilter.Value,
            SortColumn = SortColumn,
            SortAscending = SortAscending,
            Limit = VirtualResultList.PageSize
        };
}
