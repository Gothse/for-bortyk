using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using CharaRealExtension.Services;
using CharaRealExtension.Wpf.ViewModels;

namespace CharaRealExtension.Wpf.Views;

public partial class ResultsView : UserControl
{
    public ResultsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(
        object sender,
        DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is ResultsViewModel previous)
        {
            previous.SortChanged -= OnSortChanged;
            previous.PositionReset -= OnPositionReset;
        }

        if (e.NewValue is ResultsViewModel current)
        {
            current.SortChanged += OnSortChanged;
            current.PositionReset += OnPositionReset;
        }
    }

    private void OnSorting(object sender, DataGridSortingEventArgs e)
    {
        // Сортирует SQLite, а не DataGrid: иначе он прочитал бы все строки.
        e.Handled = true;

        if (DataContext is ResultsViewModel results &&
            Enum.TryParse<ResultSortColumn>(
                e.Column.SortMemberPath,
                out var column))
        {
            results.ToggleSort(column);
        }
    }

    private void OnSortChanged(object? sender, EventArgs e)
    {
        var results = (ResultsViewModel)sender!;
        var active = results.SortColumn.ToString();

        foreach (var column in ResultsGrid.Columns)
        {
            column.SortDirection =
                column.SortMemberPath != active
                    ? null
                    : results.SortAscending
                        ? ListSortDirection.Ascending
                        : ListSortDirection.Descending;
        }
    }

    private void OnPositionReset(object? sender, EventArgs e)
    {
        if (ResultsGrid.Items.Count > 0)
        {
            ResultsGrid.ScrollIntoView(ResultsGrid.Items[0]);
        }
    }
}
