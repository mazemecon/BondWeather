using System.Windows;
using System.Windows.Media;
using BondWeather.App.Ui;

namespace BondWeather.App.Controls;

/// <summary>Small rounded horizontal meter (0-100) for thermometer component heat.</summary>
public sealed class HeatBar : FrameworkElement
{
    private static readonly Brush TrackBrush = UiPalette.Freeze("#E7EEEA");

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(HeatBar),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty AccentProperty = DependencyProperty.Register(
        nameof(Accent), typeof(Brush), typeof(HeatBar),
        new FrameworkPropertyMetadata(UiPalette.Accent, FrameworkPropertyMetadataOptions.AffectsRender));

    public HeatBar()
    {
        SnapsToDevicePixels = true;
        Focusable = false;
        IsHitTestVisible = false;
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public Brush Accent
    {
        get => (Brush)GetValue(AccentProperty);
        set => SetValue(AccentProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0 || height <= 0) return;
        var radius = height / 2.0;
        dc.DrawRoundedRectangle(TrackBrush, null, new Rect(0, 0, width, height), radius, radius);
        var ratio = double.IsNaN(Value) ? 0 : Math.Clamp(Value / 100.0, 0, 1);
        if (ratio <= 0) return;
        var fillWidth = Math.Max(height, width * ratio);
        dc.DrawRoundedRectangle(Accent ?? UiPalette.Accent, null, new Rect(0, 0, fillWidth, height), radius, radius);
    }
}
