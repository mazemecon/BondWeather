using System.Windows;
using System.Windows.Media;

namespace BondWeather.App.Controls;

/// <summary>A stylised egg; whole golden egg for positive estimates, cracked green-grey for negative.</summary>
public sealed class EggGlyph : FrameworkElement
{
    private static readonly Geometry EggShape = Geometry.Parse(
        "M50,12 C68,12 79,42 79,60 C79,78 66,89 50,89 C34,89 21,78 21,60 C21,42 32,12 50,12 Z");
    private static readonly Pen GoldPen = FreezePen("#D6A047", 2.4);
    private static readonly Pen GreenPen = FreezePen("#6F9888", 2.4);
    private static readonly Pen NeutralPen = FreezeDashedPen("#A8B6AD", 2.2);
    private static readonly Pen CrackPen = FreezePen("#558575", 2.7);
    private static readonly Pen SparkPen = FreezePen("#DCA33E", 3.0);
    private static readonly Brush GoldA = FreezeBrush("#FFFDF1");
    private static readonly Brush GoldB = FreezeBrush("#F2C463");
    private static readonly Brush GreenA = FreezeBrush("#F4FAF6");
    private static readonly Brush GreenB = FreezeBrush("#B9D7C9");
    private static readonly Brush NeutralA = FreezeBrush("#FCFCF6");
    private static readonly Brush NeutralB = FreezeBrush("#E0E7DF");

    public static readonly DependencyProperty EggsProperty = DependencyProperty.Register(
        nameof(Eggs), typeof(double?), typeof(EggGlyph),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public double? Eggs
    {
        get => (double?)GetValue(EggsProperty);
        set => SetValue(EggsProperty, value);
    }

    public EggGlyph()
    {
        IsHitTestVisible = false;
        Width = 76;
        Height = 76;
    }

    protected override void OnRender(DrawingContext dc)
    {
        var size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0) return;
        dc.PushTransform(new TranslateTransform((ActualWidth - size) / 2, (ActualHeight - size) / 2));
        dc.PushTransform(new ScaleTransform(size / 100.0, size / 100.0));

        var state = Eggs is null ? 0 : Eggs.Value > 0.05 ? 1 : Eggs.Value < -0.05 ? -1 : 0;
        if (state > 0)
        {
            var glow = new SolidColorBrush(Color.FromArgb(90, 255, 224, 152));
            glow.Freeze();
            dc.DrawEllipse(glow, null, new Point(50, 56), 42, 42);
        }

        var fromBrush = state > 0 ? GoldA : state < 0 ? GreenA : NeutralA;
        var toBrush = state > 0 ? GoldB : state < 0 ? GreenB : NeutralB;
        var gradient = new RadialGradientBrush(
            ((SolidColorBrush)fromBrush).Color,
            ((SolidColorBrush)toBrush).Color)
        {
            Center = new Point(0.34, 0.26),
            GradientOrigin = new Point(0.34, 0.26),
            RadiusX = 0.88,
            RadiusY = 0.88,
        };
        gradient.Freeze();
        var pen = state > 0 ? GoldPen : state < 0 ? GreenPen : NeutralPen;
        dc.DrawGeometry(gradient, pen, EggShape);

        dc.PushTransform(new RotateTransform(-26, 37, 39));
        var shine = new SolidColorBrush(Color.FromArgb(135, 255, 255, 255));
        shine.Freeze();
        dc.DrawEllipse(shine, null, new Point(36, 37), 5.2, 9.2);
        dc.Pop();

        if (state < 0)
        {
            var crack = new StreamGeometry();
            using (var g = crack.Open())
            {
                g.BeginFigure(new Point(22, 52), false, false);
                g.LineTo(new Point(32, 45), true, true);
                g.LineTo(new Point(40, 58), true, true);
                g.LineTo(new Point(49, 48), true, true);
                g.LineTo(new Point(57, 61), true, true);
                g.LineTo(new Point(66, 49), true, true);
                g.LineTo(new Point(79, 54), true, true);
            }
            crack.Freeze();
            dc.DrawGeometry(null, CrackPen, crack);
        }
        else if (state > 0)
        {
            dc.DrawLine(SparkPen, new Point(80, 19), new Point(80, 31));
            dc.DrawLine(SparkPen, new Point(74, 25), new Point(86, 25));
        }
        dc.Pop();
        dc.Pop();
    }

    private static SolidColorBrush FreezeBrush(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }

    private static Pen FreezePen(string hex, double thickness)
    {
        var p = new Pen(FreezeBrush(hex), thickness)
        {
            LineJoin = PenLineJoin.Round,
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
        };
        p.Freeze();
        return p;
    }

    private static Pen FreezeDashedPen(string hex, double thickness)
    {
        var p = new Pen(FreezeBrush(hex), thickness)
        {
            DashStyle = new DashStyle([3.0, 2.2], 0),
            LineJoin = PenLineJoin.Round,
        };
        p.Freeze();
        return p;
    }
}
