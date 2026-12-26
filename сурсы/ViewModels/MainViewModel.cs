using System.Collections.ObjectModel;
using CharaRealExtension.Models;
using CharaRealExtension.Services;
using CharaRealExtension.Wpf.Infrastructure;
using CharaRealExtension.Wpf.Services;

namespace CharaRealExtension.Wpf.ViewModels;

/// <summary>
/// Главное окно: источники, навигация и состояние сканирования.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    public const int SourcesPage = 0;
    public const int ResultsPage = 1;
    public const int MftPage = 2;

    private readonly FileScanner _scanner;
    private readonly FolderSelectionService _folders;
    private readonly ExtensionSelectionService _extensions;
    private readonly MftScanService _mftScanner;
    private readonly DialogService _dialogs;

    private int _selectedPage;
    private string? _selectedFolder;
    private bool _parseMft;
    private MftWindowOption _mftWindow;

    public MainViewModel(
        FileScanner scanner,
        FolderSelectionService folders,
        ExtensionSelectionService extensions,
        MftScanService mftScanner,
        DialogService dialogs,
        ResultsViewModel results,
        MftViewModel mft)
    {
        _scanner = scanner;
        _folders = folders;
        _extensions = extensions;
        _mftScanner = mftScanner;
        _dialogs = dialogs;
        Results = results;
        Mft = mft;
        _mftWindow = MftWindows[1];

        Extensions = extensions.AllExtensions
            .Select(item => new ExtensionOption(extensions, item))
            .ToArray();

        AddFolderCommand = new RelayCommand(AddFolders, () => !IsScanning);
        RemoveFolderCommand = new RelayCommand(
            RemoveFolder,
            () => !IsScanning && SelectedFolder is not null);
        ClearFoldersCommand = new RelayCommand(
            ClearFolders,
            () => !IsScanning && Folders.Count > 0);
        SelectAllExtensionsCommand = new RelayCommand(
            () => SetAllExtensions(true));
        ClearExtensionsCommand = new RelayCommand(
            () => SetAllExtensions(false));
        FastScanCommand = new RelayCommand(
            () => StartScan(ScanMethod.Fast),
            () => !IsScanning);
        PreciseScanCommand = new RelayCommand(
            () => StartScan(ScanMethod.Precise),
            () => !IsScanning);
        StopCommand = new RelayCommand(Stop, () => IsScanning);
    }

    public ResultsViewModel Results { get; }

    public MftViewModel Mft { get; }

    public ObservableCollection<string> Folders { get; } = new();

    public IReadOnlyList<ExtensionOption> Extensions { get; }

    public IReadOnlyList<MftWindowOption> MftWindows { get; } =
    [
        new(MftTimeWindow.OneHour, "1 час"),
        new(MftTimeWindow.OneDay, "1 день"),
        new(MftTimeWindow.SevenDays, "7 дней"),
        new(MftTimeWindow.ThirtyDays, "30 дней")
    ];

    public RelayCommand AddFolderCommand { get; }

    public RelayCommand RemoveFolderCommand { get; }

    public RelayCommand ClearFoldersCommand { get; }

    public RelayCommand SelectAllExtensionsCommand { get; }

    public RelayCommand ClearExtensionsCommand { get; }

    public RelayCommand FastScanCommand { get; }

    public RelayCommand PreciseScanCommand { get; }

    public RelayCommand StopCommand { get; }

    public bool IsAdministrator => _mftScanner.IsAdministrator;

    public int SelectedPage
    {
        get => _selectedPage;
        set => SetProperty(ref _selectedPage, value);
    }

    public string? SelectedFolder
    {
        get => _selectedFolder;
        set
        {
            if (SetProperty(ref _selectedFolder, value))
            {
                UpdateCommands();
            }
        }
    }

    public bool ParseMft
    {
        get => _parseMft;
        set => SetProperty(ref _parseMft, value);
    }

    public MftWindowOption MftWindow
    {
        get => _mftWindow;
        set
        {
            if (value is not null)
            {
                SetProperty(ref _mftWindow, value);
            }
        }
    }

    private void AddFolders()
    {
        foreach (var path in _dialogs.PickFolders())
        {
            _folders.AddFolder(path);
        }

        RefreshFolders();
    }

    private void RemoveFolder()
    {
        if (SelectedFolder is { } folder)
        {
            _folders.RemoveFolder(folder);
            RefreshFolders();
        }
    }

    private void ClearFolders()
    {
        _folders.Clear();
        RefreshFolders();
    }

    private void RefreshFolders()
    {
        Folders.Clear();

        foreach (var folder in _folders.Folders)
        {
            Folders.Add(folder);
        }

        SelectedFolder = Folders.FirstOrDefault();
        UpdateCommands();
    }

    private void SetAllExtensions(bool selected)
    {
        foreach (var extension in Extensions)
        {
            extension.IsSelected = selected;
        }
    }

    private void UpdateCommands()
    {
        AddFolderCommand.NotifyCanExecuteChanged();
        RemoveFolderCommand.NotifyCanExecuteChanged();
        ClearFoldersCommand.NotifyCanExecuteChanged();
        FastScanCommand.NotifyCanExecuteChanged();
        PreciseScanCommand.NotifyCanExecuteChanged();
        StopCommand.NotifyCanExecuteChanged();
    }
}
