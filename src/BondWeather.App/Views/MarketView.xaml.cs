using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using BondWeather.App.ViewModels;

namespace BondWeather.App.Views;

public partial class MarketView : UserControl
{
    public MarketView()
    {
        InitializeComponent();
    }

    private void Cell_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: MatrixCellUi cell }) return;
        if (DataContext is MarketViewModel vm)
            vm.OpenCell(cell);
    }

    private void ExportEpisodesPopup_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MarketViewModel { Drawdown: var vm }) return;
        var dialog = new SaveFileDialog
        {
            Title = "导出回撤区间",
            Filter = "CSV 文件 (*.csv)|*.csv",
            FileName = $"{SafeName(vm.BenchmarkName)}_回撤区间_阈值{vm.AppliedThreshold:0.###}pct_{DateTime.Now:yyyyMMdd}.csv",
            AddExtension = true,
            OverwritePrompt = true,
        };
        if (dialog.ShowDialog() != true) return;
        try
        {
            var count = vm.ExportEpisodesCsv(dialog.FileName);
            MessageBox.Show($"已导出 {count:N0} 个达到回撤阈值的日期段。\n{dialog.FileName}", "导出成功",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"导出失败：{ex.Message}", "导出失败", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static string SafeName(string name) =>
        string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
}
