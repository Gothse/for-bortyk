using Wpf.Ui.Controls;

namespace CharaRealExtension.Wpf.Infrastructure;

/// <summary>
/// Базовое окно. Код, который генерирует XAML-компилятор, пишет имя базового
/// класса без global::, и "Wpf.Ui" внутри CharaRealExtension.Wpf не находится.
/// </summary>
public class ShellWindow : FluentWindow
{
}
