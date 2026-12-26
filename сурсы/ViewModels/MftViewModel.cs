using CharaRealExtension.Models;
using CharaRealExtension.Services;
using CharaRealExtension.Utils;
using CharaRealExtension.Wpf.Infrastructure;

namespace CharaRealExtension.Wpf.ViewModels;

/// <summary>
/// Строка таблицы MFT.
/// </summary>
public sealed class MftRow(MftEntry entry)
{
    public MftEntry Entry { get; } = entry;

    public string Name => Entry.Name;

    public string Path => Entry.ParentPath;

    public string Extension =>
        Entry.Extension == ExtensionUtils.NoExtension
            ? ExtensionUtils.NoExtensionDisplay
            : Entry.Extension;

    public string Size =>
        Entry.DataSize is { } size
            ? FileSizeFormatter.Format(size)
            : "unknown";

    public string MftChanged =>
        Entry.MftChangedUtc?.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss") ?? "unknown";

    public string Status => Entry.Status;

    public string Family => Entry.Family;

    public string Confidence => $"{Entry.Confidence}%";

    public string Record => Entry.RecordNumber.ToString();
}

/// <summary>
/// Таблица удалённых записей MFT.
/// </summary>
public sealed class MftViewModel : ObservableObject
{
    private IReadOnlyList<MftRow> _all = Array.Empty<MftRow>();
    private IReadOnlyList<MftRow> _rows = Array.Empty<MftRow>();
    private string _searchText = string.Empty;
    private string _message =
        "Включите «Парсить MFT» и запустите сканирование.";
    private int _filterVersion;

    public IReadOnlyList<MftRow> Rows
    {
        get => _rows;
        private set
        {
            if (SetProperty(ref _rows, value))
            {
                OnPropertyChanged(nameof(CountText));
            }
        }
    }

    public int TotalCount => _all.Count;

    public string CountText =>
        $"Показано: {_rows.Count:N0}    Всего: {_all.Count:N0}";

    public string Message
    {
        get => _message;
        set => SetProperty(ref _message, value);
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                _ = ApplyFilterAsync(delay: 200);
            }
        }
    }

    public async Task SetEntriesAsync(IReadOnlyList<MftEntry> entries)
    {
        _all = await Task.Run(
            () => entries.Select(entry => new MftRow(entry)).ToArray());
        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(CountText));
        await ApplyFilterAsync(delay: 0);
    }

    private async Task ApplyFilterAsync(int delay)
    {
        var version = ++_filterVersion;

        if (delay > 0)
        {
            await Task.Delay(delay);

            if (version != _filterVersion)
            {
                return;
            }
        }

        var query = _searchText.Trim();
        var all = _all;

        var rows = query.Length == 0
            ? all
            : await Task.Run(
                () => all.Where(row => Matches(row, query)).ToArray());

        if (version == _filterVersion)
        {
            Rows = rows;
        }
    }

    private static bool Matches(MftRow row, string query) =>
        Contains(row.Name, query) ||
        Contains(row.Path, query) ||
        Contains(row.Entry.Extension, query) ||
        Contains(row.Extension, query) ||
        Contains(row.Family, query) ||
        Contains(row.Entry.Status, query) ||
        Contains(row.Record, query);

    private static bool Contains(string value, string query) =>
        value.Contains(query, StringComparison.OrdinalIgnoreCase);
}
