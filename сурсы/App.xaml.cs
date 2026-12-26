using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using CharaRealExtension.Detectors;
using CharaRealExtension.Services;
using CharaRealExtension.Wpf.Services;
using CharaRealExtension.Wpf.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Wpf.Ui.Appearance;

namespace CharaRealExtension.Wpf;

public partial class App : Application
{
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            Debug.WriteLine(args.Exception);

            // До показа окна продолжать нечего: пусть процесс завершится.
            if (MainWindow is not { IsVisible: true })
            {
                return;
            }

            args.Handled = true;
            new DialogService().ShowError(
                "Непредвиденная ошибка",
                args.Exception.ToString());
        };

        ApplicationAccentColorManager.Apply(
            (Color)FindResource("AccentColor"),
            ApplicationTheme.Dark);

        _services = new ServiceCollection()
            .AddSingleton<FolderSelectionService>()
            .AddSingleton<ExtensionSelectionService>()
            .AddSingleton<MftScanService>()
            .AddSingleton<DialogService>()
            .AddSingleton(_ => new FileScanner(
                new DirectoryEnumerator(),
                () => new FileScanResultFactory(
                    DetectionEngine.CreateDefault())))
            .AddSingleton<ResultsViewModel>()
            .AddSingleton<MftViewModel>()
            .AddSingleton<MainViewModel>()
            .AddSingleton<MainWindow>()
            .BuildServiceProvider();

        MainWindow = _services.GetRequiredService<MainWindow>();
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}
