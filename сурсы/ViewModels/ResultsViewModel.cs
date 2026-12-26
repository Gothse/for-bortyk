using CharaRealExtension.Models;
using CharaRealExtension.Services;
using CharaRealExtension.Services.ResultStore;
using CharaRealExtension.Wpf.Data;
using CharaRealExtension.Wpf.Infrastructure;

namespace CharaRealExtension.Wpf.ViewModels;

/// <summary>
/// Таблица результатов: поиск, фильтры, сортировка и детали.
/// </summary>
public sealed partial class ResultsViewModel : ObservableObject
{
    private string _searchText = string.Empty;
    private SearchFieldOption _searchField;
    private StatusFilterOption _statusFilter;
    private ResultRow? _selectedRow;
    private long? _detailsId;
    private string _detailsTitle = string.Empty;
    private string _detailsText = string.Empty;
    private string _errorText = string.Empty;
    private long _totalCount;
    private bool _isLoading;

    public ResultsViewModel()
    {
        SearchFields = Enum.GetValues<SearchField>()
            .Select(field => new SearchFieldOption(
                field,
                ResultFilter.GetSearchFieldDisplayName(field)))
            .ToArray();

        _searchField = SearchFields[0];
        _statusFilter = StatusFilters[^1];

        ResetSortCommand = new RelayCommand(
            () => SetSort(ResultSortColumn.Default, ascending: true));
        CloseDetailsCommand = new RelayCommand(CloseDetails);

        Rows.PageLoaded += (_, _) => UpdateDetails();
        Rows.LoadFailed += (_, exception) => ErrorText = exception.Message;
    }

    /// <summary>Сортировка изменилась, стрелки в заголовках пора обновить.</summary>
    public event EventHandler? SortChanged;

    /// <summary>Запрос изменился, таблицу нужно прокрутить к началу.</summary>
    public event EventHandler? PositionReset;

    public VirtualResultList Rows { get; } = new();

    public IReadOnlyList<SearchFieldOption> SearchFields { get; }

    public IReadOnlyList<StatusFilterOption> StatusFilters { get; } =
    [
        new(ScanStatusFilter.All, "Все"),
        new(ScanStatusFilter.Mismatch, "Несоответствия"),
        new(ScanStatusFilter.RequiresReview, "Требуют проверки"),
        new(ScanStatusFilter.Skipped, "Пропущенные"),
        new(ScanStatusFilter.Unknown, "Неизвестные"),
        new(ScanStatusFilter.Interesting, "Требуют внимания")
    ];

    public RelayCommand ResetSortCommand { get; }

    public RelayCommand CloseDetailsCommand { get; }

    public ResultSortColumn SortColumn { get; private set; }

    public bool SortAscending { get; private set; } = true;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                _ = RefreshAfterDelayAsync();
            }
        }
    }

    public SearchFieldOption SearchField
    {
        get => _searchField;
        set
        {
            if (value is not null && SetProperty(ref _searchField, value))
            {
                RequestRefresh();
            }
        }
    }

    public StatusFilterOption StatusFilter
    {
        get => _statusFilter;
        set
        {
            if (value is not null && SetProperty(ref _statusFilter, value))
            {
                RequestRefresh();
            }
        }
    }

    public ResultRow? SelectedRow
    {
        get => _selectedRow;
        set
        {
            // Reset списка снимает выделение в DataGrid, но это не действие
            // пользователя: панель деталей должна остаться открытой.
            if (value is null && Rows.IsResetting)
            {
                return;
            }

            if (SetProperty(ref _selectedRow, value))
            {
                if (value is null)
                {
                    SetDetails(null);
                }
                else
                {
                    UpdateDetails();
                }
            }
        }
    }

    public bool HasDetails => _detailsId is not null;

    public string DetailsTitle
    {
        get => _detailsTitle;
        private set => SetProperty(ref _detailsTitle, value);
    }

    public string DetailsText
    {
        get => _detailsText;
        private set => SetProperty(ref _detailsText, value);
    }

    public string ErrorText
    {
        get => _errorText;
        private set => SetProperty(ref _errorText, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public string CountText =>
        $"Показано: {Rows.Count:N0}    Всего: {_totalCount:N0}";
}
