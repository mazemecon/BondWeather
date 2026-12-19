using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace BondWeather.App.Ui;

/// <summary>
/// Makes the first DataGrid column absorb all spare horizontal width. Star-sized
/// columns can collapse when a virtualized DataGrid is first measured inside a
/// scroll viewer, so we fit the first column explicitly from the measured widths
/// of the remaining fixed columns.
/// </summary>
public static class DataGridColumnFitter
{
    public static readonly DependencyProperty FillColumnIndexProperty = DependencyProperty.RegisterAttached(
        "FillColumnIndex", typeof(int), typeof(DataGridColumnFitter),
        new PropertyMetadata(0, OnFillIndexChanged));

    public static void SetFillColumnIndex(DependencyObject element, int value) =>
        element.SetValue(FillColumnIndexProperty, value);

    public static int GetFillColumnIndex(DependencyObject element) =>
        (int)element.GetValue(FillColumnIndexProperty);

    public static readonly DependencyProperty AutoFillFirstColumnProperty = DependencyProperty.RegisterAttached(
        "AutoFillFirstColumn", typeof(bool), typeof(DataGridColumnFitter),
        new PropertyMetadata(false, OnAutoFillChanged));

    public static void SetAutoFillFirstColumn(DependencyObject element, bool value) =>
        element.SetValue(AutoFillFirstColumnProperty, value);

    public static bool GetAutoFillFirstColumn(DependencyObject element) =>
        (bool)element.GetValue(AutoFillFirstColumnProperty);

    private static void OnAutoFillChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DataGrid grid) return;
        if ((bool)e.NewValue)
        {
            grid.SizeChanged += (_, _) => Schedule(grid);
            grid.Loaded += (_, _) => Schedule(grid);
            grid.DataContextChanged += (_, _) => Schedule(grid);
            Schedule(grid);
        }
    }

    private static void OnFillIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DataGrid grid && GetAutoFillFirstColumn(grid)) Schedule(grid);
    }

    private static void Schedule(DataGrid grid)
    {
        grid.Dispatcher.BeginInvoke(new Action(() => Fit(grid)), DispatcherPriority.Loaded);
    }

    private static void Fit(DataGrid grid)
    {
        if (grid.Columns.Count == 0 || grid.ActualWidth <= 0) return;
        var fillIndex = Math.Clamp(GetFillColumnIndex(grid), 0, grid.Columns.Count - 1);
        var fixedWidth = 0.0;
        var missing = false;
        for (var i = 0; i < grid.Columns.Count; i++)
        {
            if (i == fillIndex) continue;
            if (grid.Columns[i].ActualWidth <= 0) missing = true;
            fixedWidth += grid.Columns[i].ActualWidth;
        }
        if (missing) return;
        var target = Math.Max(150, grid.ActualWidth - fixedWidth - 3);
        var current = grid.Columns[fillIndex].ActualWidth;
        if (Math.Abs(current - target) < 2) return;
        grid.Columns[fillIndex].Width = new DataGridLength(target);
        // Actual widths of the other columns can settle one layout pass later.
        grid.Dispatcher.BeginInvoke(new Action(() =>
        {
            if (grid.Columns.Count == 0) return;
            var fill = Math.Clamp(GetFillColumnIndex(grid), 0, grid.Columns.Count - 1);
            var others = 0.0;
            for (var i = 0; i < grid.Columns.Count; i++)
                if (i != fill) others += grid.Columns[i].ActualWidth;
            var t = Math.Max(150, grid.ActualWidth - others - 3);
            if (Math.Abs(grid.Columns[fill].ActualWidth - t) >= 2)
                grid.Columns[fill].Width = new DataGridLength(t);
        }), DispatcherPriority.Background);
    }
}
