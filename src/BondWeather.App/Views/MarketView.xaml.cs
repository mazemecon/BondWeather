using System.Windows;
using System.Windows.Controls;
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
}
