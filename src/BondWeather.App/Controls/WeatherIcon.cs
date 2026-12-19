using System.Windows;
using System.Windows.Media;
using BondWeather.Core.Models;

namespace BondWeather.App.Controls;

/// <summary>Resolution-independent vector weather symbol used on the market cards.</summary>
public sealed class WeatherIcon : FrameworkElement
{
    private static readonly Geometry CloudShape = Geometry.Parse(
        "M24,66 C10,66 4,55 7,44 C10,34 20,31 28,34 C32,14 57,7 72,25 C89,19 102,32 99,46 C107,51 106,63 96,66 Z");

    private static readonly SolidColorBrush SunnyA = UiBrush("#FFF0B7");
    private static readonly SolidColorBrush SunnyB = UiBrush("#F3B83E");
    private static readonly Pen RayPen = FreezePen("#E8AE36", 4.6);
    private static readonly SolidColorBrush CloudLight = UiBrush("#EAF4FD");
    private static readonly SolidColorBrush CloudMid = UiBrush("#B7D3E7");
    private static readonly SolidColorBrush CloudDeep = UiBrush("#8EB0C8");
    private static readonly SolidColorBrush CloudDark = UiBrush("#7594A9");
    private static readonly Pen CloudPen = FreezePen("#759AB5", 2.2);
    private static readonly Pen CloudPenSoft = FreezePen("#91ADBE", 2.0);
    private static readonly Pen RainPen = FreezePen("#4F92C5", 4.6);

    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind), typeof(WeatherKind), typeof(WeatherIcon),
        new FrameworkPropertyMetadata(WeatherKind.Unknown, FrameworkPropertyMetadataOptions.AffectsRender));

    public WeatherKind Kind
    {
        get => (WeatherKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public WeatherIcon()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
    }

    protected override void OnRender(DrawingContext dc)
    {
        var size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0) return;
        dc.PushTransform(new TranslateTransform((ActualWidth - size) / 2, (ActualHeight - size) / 2));
        dc.PushTransform(new ScaleTransform(size / 100.0, size / 100.0));

        switch (Kind)
        {
            case WeatherKind.Sunny:
                DrawSun(dc, 50, 50, 19, 27, 35);
                break;
            case WeatherKind.PartlyCloudy:
                DrawSun(dc, 66, 35, 13, 20, 27);
                DrawCloud(dc, 4, 32, 86, 59, CloudLight, CloudPen);
                break;
            case WeatherKind.Overcast:
                DrawCloud(dc, 22, 5, 69, 49, CloudMid, CloudPenSoft);
                DrawCloud(dc, 4, 27, 83, 58, CloudLight, CloudPen);
                break;
            case WeatherKind.Rainy:
                DrawCloud(dc, 8, 6, 84, 61, CloudMid, CloudPen);
                dc.DrawLine(RainPen, new Point(31, 73), new Point(26, 88));
                dc.DrawLine(RainPen, new Point(51, 73), new Point(46, 88));
                dc.DrawLine(RainPen, new Point(71, 73), new Point(66, 88));
                break;
            default:
                DrawCloud(dc, 11, 18, 78, 58, CloudLight, CloudPenSoft);
                break;
        }
        dc.Pop();
        dc.Pop();
    }

    private static void DrawSun(DrawingContext dc, double cx, double cy, double radius, double rayInner, double rayOuter)
    {
        for (var i = 0; i < 8; i++)
        {
            var angle = i * Math.PI / 4;
            var p1 = new Point(cx + Math.Cos(angle) * rayInner, cy + Math.Sin(angle) * rayInner);
            var p2 = new Point(cx + Math.Cos(angle) * rayOuter, cy + Math.Sin(angle) * rayOuter);
            dc.DrawLine(RayPen, p1, p2);
        }
        var gradient = new RadialGradientBrush(
            ((SolidColorBrush)SunnyA).Color,
            ((SolidColorBrush)SunnyB).Color) { Center = new Point(0.36, 0.3), RadiusX = 0.8, RadiusY = 0.8 };
        gradient.Freeze();
        dc.DrawEllipse(gradient, null, new Point(cx, cy), radius, radius);
    }

    private static void DrawCloud(DrawingContext dc, double x, double y, double w, double h, Brush fill, Pen pen)
    {
        var geometry = CloudShape.Clone();
        geometry.Transform = new MatrixTransform(w / 110.0, 0, 0, h / 80.0, x, y);
        dc.DrawGeometry(fill, pen, geometry);
    }

    private static SolidColorBrush UiBrush(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }

    private static Pen FreezePen(string hex, double thickness)
    {
        var pen = new Pen(UiBrush(hex), thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };
        pen.Freeze();
        return pen;
    }
}
