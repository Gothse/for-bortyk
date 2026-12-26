using CharaRealExtension.Models;
using CharaRealExtension.Services;
using CharaRealExtension.Wpf.Infrastructure;

namespace CharaRealExtension.Wpf.ViewModels;

public sealed record SearchFieldOption(SearchField Value, string Title);

public sealed record StatusFilterOption(ScanStatusFilter Value, string Title);

public sealed record MftWindowOption(MftTimeWindow Value, string Title);

/// <summary>
/// Расширение с флажком выбора.
/// </summary>
public sealed class ExtensionOption : ObservableObject
{
    private readonly ExtensionSelectionService _selection;
    private readonly string _extension;

    public ExtensionOption(
        ExtensionSelectionService selection,
        string extension)
    {
        _selection = selection;
        _extension = extension;

        Title = extension == ExtensionUtils.NoExtension
            ? ExtensionUtils.NoExtensionDisplay
            : "." + extension;
    }

    public string Title { get; }

    public bool IsSelected
    {
        get => _selection.IsSelected(_extension);
        set
        {
            _selection.SetSelected(_extension, value);
            OnPropertyChanged();
        }
    }
}
