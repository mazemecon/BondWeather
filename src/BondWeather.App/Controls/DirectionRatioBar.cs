using System.Windows;
using System.Windows.Media;
using BondWeather.Core.Models;

namespace BondWeather.App.Controls;

/// <summary>A thin red / green / grey strip showing the up-down-flat composition of valid quotes.</summary>
public sealed class DirectionRatioBar : FrameworkElement
{
    public static readonly DependencyProperty StatsProperty = DependencyProperty.Register(
        nameof(Stats), typeof(MarketStats), typeof(DirectionRatioBar),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public MarketStats? Stats
    {
        get => (MarketStats?)GetValue(StatsProperty);
        set => SetValue(StatsProperty, value);
    }

    public DirectionRatioBar()
    {
        IsHitTestVisible = false;
        Height = 6;
    }

    protected override void OnRender(DrawingContext dc)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 1 || height <= 1) return;
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, height), height / 2, height / 2));
        dc.DrawRectangle(Ui.UiPalette.WithAlpha(Ui.UiPalette.Flat, 80), null, new Rect(0, 0, width, height));
        var s = Stats;
        if (s is not null && s.ValidCount > 0)
        {
            var x = 0.0;
            var up = width * s.UpCount / s.ValidCount;
            var down = width * s.DownCount / s.ValidCount;
            var flat = width - up - down;
            dc.DrawRectangle(Ui.UiPalette.Up, null, new Rect(x, 0, up, height));
            x += up;
            dc.DrawRectangle(Ui.UiPalette.Down, null, new Rect(x, 0, down, height));
            x += down;
            dc.DrawRectangle(Ui.UiPalette.Flat, null, new Rect(x, 0, Math.Max(0, flat), height));
        }
        dc.Pop();
    }
}
