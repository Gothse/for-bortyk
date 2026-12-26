using System.Diagnostics;
using CharaRealExtension.Models;
using CharaRealExtension.Services.ResultStore;
using CharaRealExtension.Wpf.Infrastructure;

namespace CharaRealExtension.Wpf.ViewModels;

public sealed partial class MainViewModel
{
    private CancellationTokenSource? _cancellation;
    private Task _scanTask = Task.CompletedTask;
    private IResultStore? _store;
    private bool _isClosing;

    public void Stop()
    {
        if (_cancellation is { } cancellation)
        {
            StatusText = "Остановка";
            cancellation.Cancel();
        }
    }

    /// <summary>
    /// Останавливает сканирование и закрывает временное хранилище.
    /// </summary>
    public async Task ShutdownAsync()
    {
        _isClosing = true;
        Stop();
        await _scanTask;
        await CloseStoreAsync();
    }

    private void StartScan(ScanMethod method)
    {
        if (IsScanning || _isClosing)
        {
            return;
        }

        if (_folders.Folders.Count == 0)
        {
            SelectedPage = SourcesPage;
            _dialogs.ShowInfo("Сканирование", "Добавьте хотя бы одну папку.");
            return;
        }

        _scanTask = ScanAsync(method);
    }

    private async Task ScanAsync(ScanMethod method)
    {
        var roots = _folders.Folders.ToArray();
        var extensions = _extensions.CreateSnapshot();
        var mftTask = Task.CompletedTask;
        Exception? failure = null;

        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;

        SetProgress(null);
        IsScanning = true;
        StatusText = "Подготовка";
        SelectedPage = ResultsPage;

        try
        {
            await CloseStoreAsync();
            await Mft.SetEntriesAsync(Array.Empty<MftEntry>());

            var store = SqliteResultStore.CreateTemporary(roots);
            _store = store;

            // Схема должна существовать до первого чтения таблицей.
            await Task.Run(() => store.InitializeAsync(cancellation.Token));
            Results.Attach(store);

            var scan = _scanner.ScanAsync(
                roots,
                extensions,
                method,
                store,
                new ThrottledProgress(
                    ApplyProgress,
                    TimeSpan.FromMilliseconds(300)),
                cancellation.Token);

            if (ParseMft)
            {
                mftTask = ReadMftAsync(roots, extensions, cancellation.Token);
            }

            ApplyProgress(await scan);

            if (!mftTask.IsCompleted)
            {
                StatusText = "Чтение MFT";
            }

            await mftTask;
            Percent = 100;
            StatusText = cancellation.IsCancellationRequested
                ? "Остановлено"
                : "Завершено";
        }
        catch (OperationCanceledException)
        {
            StatusText = "Остановлено";
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            failure = exception;
            StatusText = "Ошибка";
            cancellation.Cancel();
        }

        // ReadMftAsync сам обрабатывает свои ошибки.
        await mftTask;

        CurrentFile = NoFile;
        _cancellation = null;

        if (!_isClosing)
        {
            await Results.RefreshFinalAsync(_progress?.Committed ?? 0);
        }

        IsScanning = false;

        if (failure is not null && !_isClosing)
        {
            _dialogs.ShowError("Ошибка сканирования", failure.ToString());
        }
    }

    private async Task ReadMftAsync(
        IReadOnlyList<string> roots,
        IReadOnlySet<string> extensions,
        CancellationToken cancellationToken)
    {
        if (!_mftScanner.IsAdministrator)
        {
            Mft.Message = "Для парсинга MFT требуются права администратора.";
            return;
        }

        Mft.Message = "Чтение MFT…";

        try
        {
            var entries = await _mftScanner.ReadAsync(
                roots,
                extensions,
                MftWindow.Value,
                cancellationToken);

            await Mft.SetEntriesAsync(entries);
            Mft.Message = entries.Count == 0
                ? "Удалённых записей за выбранный период не найдено."
                : string.Empty;
        }
        catch (OperationCanceledException)
        {
            Mft.Message = "Чтение MFT остановлено.";
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            Mft.Message = $"Не удалось прочитать MFT: {exception.Message}";
        }
    }

    private async Task CloseStoreAsync()
    {
        await Results.DetachAsync();

        if (_store is { } store)
        {
            _store = null;
            await Task.Run(store.Dispose);
        }
    }
}
