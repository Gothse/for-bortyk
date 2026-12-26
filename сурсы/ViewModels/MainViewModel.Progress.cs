using CharaRealExtension.Services;

namespace CharaRealExtension.Wpf.ViewModels;

public sealed partial class MainViewModel
{
    private const string NoFile = "нет";

    private ScanProgress? _progress;
    private bool _isScanning;
    private string _statusText = "Готово";
    private string _currentFile = NoFile;
    private int _percent;

    public bool IsScanning
    {
        get => _isScanning;
        private set
        {
            if (SetProperty(ref _isScanning, value))
            {
                OnPropertyChanged(nameof(IsIndeterminate));
                UpdateCommands();
            }
        }
    }

    /// <summary>В быстром режиме общее число файлов заранее неизвестно.</summary>
    public bool IsIndeterminate => IsScanning && _progress is not { Total: > 0 };

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string CurrentFile
    {
        get => _currentFile;
        private set => SetProperty(ref _currentFile, value);
    }

    public int Percent
    {
        get => _percent;
        private set => SetProperty(ref _percent, value);
    }

    public long TotalFiles => _progress?.Processed ?? 0;

    public long Normal => _progress?.Normal ?? 0;

    public long Mismatch => _progress?.Mismatch ?? 0;

    public long Ambiguous => _progress?.Ambiguous ?? 0;

    public long Unknown => _progress?.Unknown ?? 0;

    public long Skipped => _progress?.Skipped ?? 0;

    public string ProcessedText =>
        _progress is { Total: > 0 } progress
            ? $"Обработано {progress.Examined:N0} из {progress.Total:N0}"
            : $"Обработано {_progress?.Examined ?? 0:N0}";

    private void ApplyProgress(ScanProgress progress)
    {
        // Отчёт мог прийти в очередь UI уже после завершения.
        if (_cancellation is not { } cancellation)
        {
            return;
        }

        SetProgress(progress);
        CurrentFile = string.IsNullOrWhiteSpace(progress.CurrentPath)
            ? NoFile
            : progress.CurrentPath;

        if (!cancellation.IsCancellationRequested)
        {
            StatusText = progress.IsFinal ? "Завершение" : "Сканирование";
            Results.OnCommitted(progress.Committed);
        }
    }

    private void SetProgress(ScanProgress? progress)
    {
        _progress = progress;
        Percent = progress is { Total: > 0 } ? progress.Percent : 0;

        OnPropertyChanged(nameof(TotalFiles));
        OnPropertyChanged(nameof(ProcessedText));
        OnPropertyChanged(nameof(Normal));
        OnPropertyChanged(nameof(Mismatch));
        OnPropertyChanged(nameof(Ambiguous));
        OnPropertyChanged(nameof(Unknown));
        OnPropertyChanged(nameof(Skipped));
        OnPropertyChanged(nameof(IsIndeterminate));
    }
}
