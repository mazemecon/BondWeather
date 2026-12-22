using System.Globalization;
using System.Windows;
using System.Windows.Media;
using BondWeather.App.Ui;

namespace BondWeather.App.Controls;

/// <summary>
/// Dependency-free semicircular gauge for the bond-market temperature (0-100).
/// Cold (cheap) sits on the left, hot (expensive) on the right.
/// </summary>
public sealed class ThermometerGauge : FrameworkElement
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly Typeface Regular = new(new FontFamily("Microsoft YaHei UI, Segoe UI"),
        FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly Typeface Bold = new(new FontFamily("Microsoft YaHei UI, Segoe UI"),
        FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
    private static readonly Brush Ink = UiPalette.Freeze("#1B3642");
    private static readonly Brush TrackBrush = UiPalette.Freeze("#E7EEEA");
    private static readonly Brush TickBrush = UiPalette.Freeze("#B4C3BE");
    private static readonly Brush LabelBrush = UiPalette.Freeze("#8A9B98");
    private static readonly Brush MutedBrush = UiPalette.Freeze("#7F918E");
    private static readonly Brush ColdTrackBrush = UiPalette.Freeze("#CFE2EF");
    private static readonly Brush ColdValueBrush = UiPalette.Freeze("#3F86C0");
    private static readonly Brush ColdMarkerBrush = UiPalette.Freeze("#2B6C9A");
    private static readonly Pen ColdMarkerPen = CreateMarkerPen();

    public static readonly DependencyProperty ScoreProperty = DependencyProperty.Register(
        nameof(Score), typeof(double), typeof(ThermometerGauge),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>User-defined cold threshold (0-100); the arc below it is drawn blue. NaN hides it.</summary>
    public static readonly DependencyProperty ThresholdProperty = DependencyProperty.Register(
        nameof(Threshold), typeof(double), typeof(ThermometerGauge),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ZoneLabelProperty = DependencyProperty.Register(
        nameof(ZoneLabel), typeof(string), typeof(ThermometerGauge),
        new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ZoneBrushProperty = DependencyProperty.Register(
        nameof(ZoneBrush), typeof(Brush), typeof(ThermometerGauge),
        new FrameworkPropertyMetadata(UiPalette.Ink, FrameworkPropertyMetadataOptions.AffectsRender));

    public ThermometerGauge()
    {
        SnapsToDevicePixels = true;
        Focusable = false;
        IsHitTestVisible = false;
    }

    /// <summary>Temperature 0-100; NaN renders the empty state.</summary>
    public double Score
    {
        get => (double)GetValue(ScoreProperty);
        set => SetValue(ScoreProperty, value);
    }

    public string ZoneLabel
    {
        get => (string)GetValue(ZoneLabelProperty);
        set => SetValue(ZoneLabelProperty, value);
    }

    public Brush ZoneBrush
    {
        get => (Brush)GetValue(ZoneBrushProperty);
        set => SetValue(ZoneBrushProperty, value);
    }

    /// <summary>Custom cold threshold; the portion of the arc below it is shown in blue.</summary>
    public double Threshold
    {
        get => (double)GetValue(ThresholdProperty);
        set => SetValue(ThresholdProperty, value);
    }

    private static Pen CreateMarkerPen()
    {
        var pen = new Pen(ColdMarkerBrush, 2.0) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        pen.Freeze();
        return pen;
    }

    protected override void OnRender(DrawingContext dc)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0 || height <= 0) return;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, width, height));

        var cx = width / 2.0;
        var cy = height - 86.0;
        var radius = Math.Min(width / 2.0 - 36.0, cy - 44.0);
        if (radius < 40 || cy < 30) return;

        var thickness = 16.0;
        var hasData = !double.IsNaN(Score) && !double.IsInfinity(Score);
        var score = hasData ? Math.Clamp(Score, 0, 100) : 0;
        var hasThreshold = !double.IsNaN(Threshold) && !double.IsInfinity(Threshold);
        var threshold = hasThreshold ? Math.Clamp(Threshold, 0, 100) : 0;

        // Full arc track.
        var trackPen = new Pen(TrackBrush, thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
        };
        trackPen.Freeze();
        dc.DrawGeometry(null, trackPen, ArcGeometry(cx, cy, radius, 0, 100));

        // The part of the track below the cold threshold is tinted blue (cold).
        if (hasThreshold && threshold > 0.2)
        {
            var coldTrackPen = new Pen(ColdTrackBrush, thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
            };
            coldTrackPen.Freeze();
            dc.DrawGeometry(null, coldTrackPen, ArcGeometry(cx, cy, radius, 0, threshold));
        }

        // Colour arc for the filled portion: blue (cold) below the threshold, warm gradient above.
        if (hasData && score > 0.2)
        {
            if (hasThreshold)
            {
                var coldEnd = Math.Min(score, threshold);
                if (coldEnd > 0.2)
                {
                    var coldPen = new Pen(ColdValueBrush, thickness)
                    {
                        StartLineCap = PenLineCap.Round,
                        EndLineCap = PenLineCap.Round,
                    };
                    coldPen.Freeze();
                    dc.DrawGeometry(null, coldPen, ArcGeometry(cx, cy, radius, 0, coldEnd));
                }
                if (score > threshold)
                {
                    var warmStart = Math.Max(threshold, 0);
                    var gradient = new LinearGradientBrush
                    {
                        StartPoint = new Point(0, 0),
                        EndPoint = new Point(1, 0),
                    };
                    gradient.GradientStops.Add(new GradientStop(UiPalette.Freeze("#CFA854").Color, 0.00));
                    gradient.GradientStops.Add(new GradientStop(UiPalette.Freeze("#DC8A4C").Color, 0.45));
                    gradient.GradientStops.Add(new GradientStop(UiPalette.Freeze("#D25640").Color, 1.00));
                    gradient.Freeze();
                    var warmPen = new Pen(gradient, thickness)
                    {
                        StartLineCap = warmStart > 0.2 ? PenLineCap.Flat : PenLineCap.Round,
                        EndLineCap = PenLineCap.Round,
                    };
                    warmPen.Freeze();
                    dc.DrawGeometry(null, warmPen, ArcGeometry(cx, cy, radius, warmStart, score));
                }
            }
            else
            {
                var gradient = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 0),
                };
                gradient.GradientStops.Add(new GradientStop(UiPalette.Freeze("#4A86AD").Color, 0.00));
                gradient.GradientStops.Add(new GradientStop(UiPalette.Freeze("#57A39B").Color, 0.28));
                gradient.GradientStops.Add(new GradientStop(UiPalette.Freeze("#CFA854").Color, 0.52));
                gradient.GradientStops.Add(new GradientStop(UiPalette.Freeze("#DC8A4C").Color, 0.76));
                gradient.GradientStops.Add(new GradientStop(UiPalette.Freeze("#D25640").Color, 1.00));
                gradient.Freeze();
                var valuePen = new Pen(gradient, thickness)
                {
                    StartLineCap = PenLineCap.Round,
                    EndLineCap = PenLineCap.Round,
                };
                valuePen.Freeze();
                dc.DrawGeometry(null, valuePen, ArcGeometry(cx, cy, radius, 0, score));
            }
        }

        DrawTicks(dc, cx, cy, radius);
        if (hasThreshold) DrawThresholdMarker(dc, cx, cy, radius, thickness, threshold);
        DrawScaleLabels(dc, cx, cy, radius);
        if (hasData) DrawNeedle(dc, cx, cy, radius, score);
        DrawCenterText(dc, cx, cy, hasData, score);
    }

    private void DrawThresholdMarker(DrawingContext dc, double cx, double cy, double radius, double thickness, double threshold)
    {
        var outer = PointOnArc(cx, cy, radius + thickness / 2 + 5, threshold);
        var inner = PointOnArc(cx, cy, radius - thickness / 2 - 5, threshold);
        dc.DrawLine(ColdMarkerPen, outer, inner);
        var halo = new Pen(Brushes.White, 1.4);
        halo.Freeze();
        dc.DrawEllipse(ColdMarkerBrush, halo, outer, 3.6, 3.6);
    }

    private void DrawTicks(DrawingContext dc, double cx, double cy, double radius)
    {
        for (var step = 0; step <= 20; step++)
        {
            var value = step * 5.0;
            var major = step % 2 == 0;
            var outer = PointOnArc(cx, cy, radius - 12, value);
            var inner = PointOnArc(cx, cy, radius - (major ? 21 : 17), value);
            var pen = new Pen(major ? TickBrush : TrackBrush, major ? 1.4 : 1.0);
            pen.Freeze();
            dc.DrawLine(pen, outer, inner);
        }
    }

    private void DrawScaleLabels(DrawingContext dc, double cx, double cy, double radius)
    {
        foreach (var value in new double[] { 0, 20, 40, 60, 80, 100 })
        {
            var text = Text(value.ToString("0", Inv), 10, LabelBrush, false);
            var point = PointOnArc(cx, cy, radius + 22, value);
            dc.DrawText(text, new Point(point.X - text.Width / 2, point.Y - text.Height / 2));
        }
    }

    private void DrawNeedle(DrawingContext dc, double cx, double cy, double radius, double score)
    {
        var angle = Math.PI - score / 100.0 * Math.PI;
        var dx = Math.Cos(angle);
        var dy = -Math.Sin(angle);
        var length = radius - 18;
        var tip = new Point(cx + dx * length, cy + dy * length);
        var px = -dy;
        var py = dx;
        var halfWidth = 4.4;
        var base1 = new Point(cx + px * halfWidth, cy + py * halfWidth);
        var base2 = new Point(cx - px * halfWidth, cy - py * halfWidth);

        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            g.BeginFigure(tip, true, true);
            g.LineTo(base1, true, true);
            g.LineTo(base2, true, true);
        }
        geometry.Freeze();
        var needlePen = new Pen(Brushes.White, 1.2) { LineJoin = PenLineJoin.Round };
        needlePen.Freeze();
        dc.DrawGeometry(Ink, needlePen, geometry);

        var hubPen = new Pen(Brushes.White, 2.2);
        hubPen.Freeze();
        dc.DrawEllipse(Ink, hubPen, new Point(cx, cy), 7.6, 7.6);
        dc.DrawEllipse(Brushes.White, null, new Point(cx, cy), 2.3, 2.3);
    }

    private void DrawCenterText(DrawingContext dc, double cx, double cy, bool hasData, double score)
    {
        var scoreText = Text(hasData ? score.ToString("0.0", Inv) + "°" : "--", 31, Ink, true);
        dc.DrawText(scoreText, new Point(cx - scoreText.Width / 2, cy + 15));

        var zoneBrush = hasData ? (ZoneBrush ?? Ink) : MutedBrush;
        var zoneText = Text(hasData && !string.IsNullOrWhiteSpace(ZoneLabel) ? ZoneLabel : "等待数据", 13, zoneBrush, true);
        dc.DrawText(zoneText, new Point(cx - zoneText.Width / 2, cy + 15 + scoreText.Height + 3));
    }

    private static Point PointOnArc(double cx, double cy, double radius, double score)
    {
        var angle = Math.PI - Math.Clamp(score, 0, 100) / 100.0 * Math.PI;
        return new Point(cx + radius * Math.Cos(angle), cy - radius * Math.Sin(angle));
    }

    private static StreamGeometry ArcGeometry(double cx, double cy, double radius, double from, double to)
    {
        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            var start = PointOnArc(cx, cy, radius, from);
            var end = PointOnArc(cx, cy, radius, to);
            g.BeginFigure(start, false, false);
            g.ArcTo(end, new Size(radius, radius), 0, false, SweepDirection.Clockwise, true, false);
        }
        geometry.Freeze();
        return geometry;
    }

    private FormattedText Text(string text, double size, Brush brush, bool bold)
    {
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var typeface = bold ? Bold : Regular;
        return new FormattedText(text, CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight,
            typeface, size, brush, dpi);
    }
}
