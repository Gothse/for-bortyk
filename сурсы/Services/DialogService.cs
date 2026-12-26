using System.Windows;
using Microsoft.Win32;

namespace CharaRealExtension.Wpf.Services;

/// <summary>
/// Системные диалоги.
/// </summary>
public sealed class DialogService
{
    public IReadOnlyList<string> PickFolders()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Выберите папку для сканирования",
            Multiselect = true
        };

        return dialog.ShowDialog(Application.Current.MainWindow) == true
            ? dialog.FolderNames
            : Array.Empty<string>();
    }

    public void ShowInfo(string title, string message) =>
        Show(title, message, MessageBoxImage.Information);

    public void ShowError(string title, string message) =>
        Show(title, message, MessageBoxImage.Error);

    private static void Show(
        string title,
        string message,
        MessageBoxImage image)
    {
        if (Application.Current?.MainWindow is { IsVisible: true } owner)
        {
            MessageBox.Show(owner, message, title, MessageBoxButton.OK, image);
        }
        else
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, image);
        }
    }
}
