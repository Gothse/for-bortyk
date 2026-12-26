using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using CharaRealExtension.Wpf.Infrastructure;
using CharaRealExtension.Wpf.ViewModels;

namespace CharaRealExtension.Wpf;

public partial class MainWindow : ShellWindow
{
    private const double NavigationItemHeight = 48;

    private readonly MainViewModel _model;
    private bool _isClosing;
    private bool _canClose;

    public MainWindow(MainViewModel model)
    {
        _model = model;
        InitializeComponent();
        DataContext = model;

        model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.SelectedPage))
            {
                ShowPage();
            }
        };

        ShowPage();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _model.IsScanning)
        {
            _model.Stop();
            e.Handled = true;
        }
        else if (e.Key == Key.F5 && !_model.IsScanning)
        {
            _model.PreciseScanCommand.Execute(null);
            e.Handled = true;
        }

        base.OnPreviewKeyDown(e);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_canClose)
        {
            e.Cancel = true;

            if (!_isClosing)
            {
                _isClosing = true;
                _ = CloseAfterShutdownAsync();
            }
        }

        base.OnClosing(e);
    }

    private async Task CloseAfterShutdownAsync()
    {
        // Close нельзя вызывать, пока выполняется OnClosing.
        await Dispatcher.Yield(DispatcherPriority.Background);

        try
        {
            await _model.ShutdownAsync();
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
        }

        _canClose = true;
        Close();
    }

    private void ShowPage()
    {
        var page = _model.SelectedPage;

        Sources.Visibility = ToVisibility(page == MainViewModel.SourcesPage);
        Results.Visibility = ToVisibility(page == MainViewModel.ResultsPage);
        Mft.Visibility = ToVisibility(page == MainViewModel.MftPage);

        IndicatorShift.BeginAnimation(
            TranslateTransform.YProperty,
            new DoubleAnimation(
                Math.Max(0, page) * NavigationItemHeight,
                TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
    }

    private static Visibility ToVisibility(bool visible) =>
        visible ? Visibility.Visible : Visibility.Collapsed;
}
