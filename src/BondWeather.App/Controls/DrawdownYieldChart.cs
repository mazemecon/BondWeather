using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using BondWeather.App.Ui;

namespace BondWeather.App.Controls;

/// <summary>
/// Two non-overlapping panes sharing one date axis: drawdown % on top and the
/// 10-year China government bond yield on the bottom. Hovering shows both values
/// for the same date so the relationship between the two series is visible.
/// </summary>
public sealed class DrawdownYieldChart : FrameworkElement
{
    private static readonly Typeface Regular =
        new(new FontFamily("Microsoft YaHei UI, Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly Typeface SemiBold =
        new(new FontFamily("Microsoft YaHei UI, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly CultureInfo Chinese = CultureInfo.GetCultureInfo("zh-CN");
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly Pen GridPen = FreezePen("#E8EEEA", 1.0);
    private static readonly Pen AxisPen = FreezePen("#B7C5C0", 1.0);
    private static readonly Pen ThresholdPen = FreezeDashedPen("#D85742", 1.4);
    private static readonly Pen CrosshairPen = FreezeDashedPen("#7E9693", 1.0);
    private static readonly Brush PanelFill = UiPalette.Freeze("#FBFDFC");
    private static readonly Brush DrawdownBrush = UiPalette.Freeze("#B96B56");
    private static readonly Brush YieldBrush = UiPalette.Freeze("#3E78A0");
    private static readonly Brush TooltipFill = UiPalette.Freeze("#F3142B37");
    private static readonly Brush TooltipStroke = UiPalette.Freeze("#5E7882");

    private const double LeftMargin = 66;
    private const double RightMargin = 18;
    private const double TopMargin = 10;
    private const double PaneGap = 42;
    private const double BottomMargin = 32;

    private DateTime? _hoverDate;

    public static readonly DependencyProperty DrawdownPointsProperty = DependencyProperty.Register(
        nameof(DrawdownPoints), typeof(IReadOnlyList<ChartPoint>), typeof(DrawdownYieldChart),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnPointsChanged));

    public static readonly DependencyProperty YieldPointsProperty = DependencyProperty.Register(
        nameof(YieldPoints), typeof(IReadOnlyList<ChartPoint>), typeof(DrawdownYieldChart),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnPointsChanged));

    public static readonly DependencyProperty ThresholdPctProperty = DependencyProperty.Register(
        nameof(ThresholdPct), typeof(double), typeof(DrawdownYieldChart),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public IReadOnlyList<ChartPoint>? DrawdownPoints
    {
        get => (IReadOnlyList<ChartPoint>?)GetValue(DrawdownPointsProperty);
        set => SetValue(DrawdownPointsProperty, value);
    }

    public IReadOnlyList<ChartPoint>? YieldPoints
    {
        get => (IReadOnlyList<ChartPoint>?)GetValue(YieldPointsProperty);
        set => SetValue(YieldPointsProperty, value);
    }

    public double ThresholdPct
    {
        get => (double)GetValue(ThresholdPctProperty);
        set => SetValue(ThresholdPctProperty, value);
    }

    public DrawdownYieldChart()
    {
        ClipToBounds = true;
        SnapsToDevicePixels = true;
        Focusable = false;
        Cursor = Cursors.Cross;
    }

    private static void OnPointsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DrawdownYieldChart chart) chart._hoverDate = null;
    }

    private static (DateTime Start, DateTime End) Domain(IReadOnlyList<ChartPoint>? drawdown, IReadOnlyList<ChartPoint>? yields)
    {
        DateTime? min = null, max = null;
        void Add(IReadOnlyList<ChartPoint>? list)
        {
            if (list is null || list.Count == 0) return;
            if (min is null || list[0].Date < min) min = list[0].Date;
            if (max is null || list[^1].Date > max) max = list[^1].Date;
        }
        Add(drawdown);
        Add(yields);
        return (min ?? DateTime.MinValue, max ?? DateTime.MinValue);
    }

    private (Rect Top, Rect Bottom) Plots(DateTime start, DateTime end)
    {
        var width = Math.Max(10, ActualWidth - LeftMargin - RightMargin);
        var usable = Math.Max(120, ActualHeight - (TopMargin + 16) - BottomMargin - PaneGap);
        var topHeight = Math.Max(60, usable * 0.54);
        var bottomHeight = Math.Max(56, usable - topHeight);
        var top = new Rect(LeftMargin, TopMargin + 16, width, topHeight);
        var bottom = new Rect(LeftMargin, top.Bottom + PaneGap, width, bottomHeight);
        return (top, bottom);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var drawdown = DrawdownPoints;
        var yields = YieldPoints;
        if ((drawdown is null || drawdown.Count == 0) && (yields is null || yields.Count == 0)) return;
        var (start, end) = Domain(drawdown, yields);
        var (top, bottom) = Plots(start, end);
        var pos = e.GetPosition(this);
        if (pos.X < top.Left || pos.X > top.Right || pos.Y < top.Top || pos.Y > bottom.Bottom)
        {
            if (_hoverDate is not null)
            {
                _hoverDate = null;
                InvalidateVisual();
            }
            return;
        }
        var ratio = Math.Clamp((pos.X - top.Left) / Math.Max(1, top.Width), 0, 1);
        var date = start + (end - start) * ratio;
        if (_hoverDate != date)
        {
            _hoverDate = date;
            InvalidateVisual();
        }
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverDate is not null)
        {
            _hoverDate = null;
            InvalidateVisual();
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0 || height <= 0) return;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, width, height));
        var drawdown = DrawdownPoints ?? [];
        var yields = YieldPoints ?? [];
        var (start, end) = Domain(drawdown, yields);
        if (start == DateTime.MinValue || end <= start)
        {
            var msg = Text("暂无回撤或十年期国债收益率数据", 13, UiPalette.Subtle, false);
            dc.DrawText(msg, new Point((width - msg.Width) / 2, (height - msg.Height) / 2));
            return;
        }
        var (top, bottom) = Plots(start, end);
        var span = Math.Max(1, (end - start).TotalDays);
        double X(DateTime date) => top.Left + (date - start).TotalDays / span * top.Width;

        // Panels and shared vertical date grid.
        dc.DrawRoundedRectangle(PanelFill, null, top, 6, 6);
        dc.DrawRoundedRectangle(PanelFill, null, bottom, 6, 6);
        var xTicks = BuildXTicks(start, end);
        foreach (var tick in xTicks)
        {
            var x = X(tick);
            dc.DrawLine(GridPen, new Point(x, top.Top), new Point(x, top.Bottom));
            dc.DrawLine(GridPen, new Point(x, bottom.Top), new Point(x, bottom.Bottom));
        }
        DrawXAxis(dc, top, bottom, xTicks, X);

        // Top pane: drawdown (%).
        var drawValues = drawdown.Select(p => p.DrawdownPct ?? p.Value).ToList();
        var (dMin, dMax, dStep) = ComputeAxis(drawValues, forceZeroTop: true);
        double DY(double value) => top.Top + (dMax - value) / Math.Max(1e-9, dMax - dMin) * top.Height;
        DrawYAxis(dc, top, dMin, dMax, dStep, DY, negative: true);
        DrawBandTitle(dc, top, "回撤曲线（%）", "上图 · 越深表示距前高越远");
        if (drawdown.Count > 1)
        {
            dc.DrawGeometry(GradientBrush("#33B96B56", "#05B96B56"), null,
                BuildArea(drawdown, p => DY(p.DrawdownPct ?? p.Value), top.Bottom, X));
            dc.DrawGeometry(null, new Pen(DrawdownBrush, 1.8) { LineJoin = PenLineJoin.Round }, BuildLine(drawdown, p => DY(p.DrawdownPct ?? p.Value), X));
        }
        var threshold = -Math.Abs(ThresholdPct);
        if (threshold > dMin && threshold < dMax)
        {
            var y = DY(threshold);
            dc.DrawLine(ThresholdPen, new Point(top.Left, y), new Point(top.Right, y));
            var tl = Text($"阈值 {threshold:0.##}%", 9.5, UiPalette.Danger, true);
            dc.DrawText(tl, new Point(top.Right - tl.Width - 4, y - tl.Height - 1));
        }
        DrawThresholdSegments(dc, drawdown, threshold, X, p => DY(p.DrawdownPct ?? p.Value));

        // Bottom pane: 10-year treasury yield (%).
        var yValues = yields.Select(p => p.Value).ToList();
        var (yMin, yMax, yStep) = ComputeAxis(yValues, forceZeroTop: false);
        double YY(double value) => bottom.Top + (yMax - value) / Math.Max(1e-9, yMax - yMin) * bottom.Height;
        DrawYAxis(dc, bottom, yMin, yMax, yStep, YY, negative: false);
        DrawBandTitle(dc, bottom, "十年期国债收益率（%，2006年起）", null);
        if (yields.Count > 1)
        {
            dc.DrawGeometry(GradientBrush("#2F3E78A0", "#053E78A0"), null,
                BuildArea(yields, p => YY(p.Value), bottom.Bottom, X));
            dc.DrawGeometry(null, new Pen(YieldBrush, 1.9) { LineJoin = PenLineJoin.Round }, BuildLine(yields, p => YY(p.Value), X));
        }
        DrawAxes(dc, top, bottom);

        if (_hoverDate is { } hover)
            DrawHover(dc, top, bottom, X, DY, YY, hover, drawdown, yields);
    }

    private static int NearestIndex(IReadOnlyList<ChartPoint> points, DateTime date)
    {
        if (points.Count == 0) return -1;
        var lo = 0;
        var hi = points.Count - 1;
        while (lo < hi)
        {
            var mid = (lo + hi) / 2;
            if (points[mid].Date < date) lo = mid + 1; else hi = mid;
        }
        if (lo > 0 && Math.Abs((points[lo - 1].Date - date).TotalDays) < Math.Abs((points[lo].Date - date).TotalDays))
            lo--;
        return lo;
    }

    private void DrawHover(DrawingContext dc, Rect top, Rect bottom, Func<DateTime, double> x,
        Func<double, double> yDrawdown, Func<double, double> yYield, DateTime date,
        IReadOnlyList<ChartPoint> drawdown, IReadOnlyList<ChartPoint> yields)
    {
        var px = x(date);
        dc.DrawLine(CrosshairPen, new Point(px, top.Top), new Point(px, top.Bottom));
        dc.DrawLine(CrosshairPen, new Point(px, bottom.Top), new Point(px, bottom.Bottom));
        var di = NearestIndex(drawdown, date);
        var yi = NearestIndex(yields, date);
        ChartPoint? dp = di >= 0 && Math.Abs((drawdown[di].Date - date).TotalDays) <= 7 ? drawdown[di] : null;
        ChartPoint? yp = yi >= 0 && Math.Abs((yields[yi].Date - date).TotalDays) <= 7 ? yields[yi] : null;
        if (dp is not null)
        {
            var py = yDrawdown(dp.DrawdownPct ?? dp.Value);
            dc.DrawEllipse(Brushes.White, null, new Point(x(dp.Date), py), 5, 5);
            dc.DrawEllipse(DrawdownBrush, null, new Point(x(dp.Date), py), 3.2, 3.2);
        }
        if (yp is not null)
        {
            var py = yYield(yp.Value);
            dc.DrawEllipse(Brushes.White, null, new Point(x(yp.Date), py), 5, 5);
            dc.DrawEllipse(YieldBrush, null, new Point(x(yp.Date), py), 3.2, 3.2);
        }
        var lines = new List<(string Label, string Value)>
        {
            ("回撤", dp is null ? "--" : FormatSigned(dp.DrawdownPct ?? dp.Value, 2) + "%"),
            ("前高", dp?.RunningPeak is { } peak ? peak.ToString("F4", Inv) : "--"),
            ("10年国债收益率", yp is null ? "--" : yp.Value.ToString("F3", Inv) + "%"),
            ("较前日", yp?.DailyReturnPct is { } bp ? FormatSigned(bp, 1) + "BP" : "--"),
        };
        var datePoint = dp ?? yp;
        var dateText = datePoint is null ? date.ToString("yyyy-MM-dd", Inv) : datePoint.Date.ToString("yyyy-MM-dd ddd", Chinese);
        var dateFormatted = Text(dateText, 10.5, UiPalette.Gold, true);
        var formatted = lines.Select(l => (Label: Text(l.Label, 10.5, UiPalette.Freeze("#B7C8CC"), false),
            Value: Text(l.Value, 10.5, Brushes.White, true))).ToList();
        var contentWidth = Math.Max(dateFormatted.Width, formatted.Max(l => l.Label.Width + l.Value.Width + 14));
        var boxWidth = contentWidth + 22;
        var boxHeight = 10 + dateFormatted.Height + 4 + formatted.Count * 19;
        var left = px + 14;
        if (left + boxWidth > top.Right) left = px - 14 - boxWidth;
        left = Math.Clamp(left, top.Left + 2, Math.Max(top.Left + 2, top.Right - boxWidth - 2));
        var boxTop = top.Top + 24;
        var box = new Rect(left, boxTop, boxWidth, boxHeight);
        dc.DrawRoundedRectangle(TooltipFill, new Pen(TooltipStroke, 1), box, 9, 9);
        dc.DrawText(dateFormatted, new Point(left + 11, boxTop + 7));
        var cy = boxTop + 7 + dateFormatted.Height + 3;
        foreach (var (label, value) in formatted)
        {
            dc.DrawText(label, new Point(left + 11, cy));
            dc.DrawText(value, new Point(left + boxWidth - value.Width - 11, cy));
            cy += 19;
        }
    }

    private static void DrawThresholdSegments(DrawingContext dc, IReadOnlyList<ChartPoint> points, double threshold,
        Func<DateTime, double> x, Func<ChartPoint, double> y)
    {
        if (points.Count < 2) return;
        var pen = FreezePen("#D85742", 2.5);
        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            var drawing = false;
            for (var i = 0; i < points.Count; i++)
            {
                var below = (points[i].DrawdownPct ?? points[i].Value) <= threshold + 1e-9;
                if (below)
                {
                    if (!drawing)
                    {
                        g.BeginFigure(new Point(x(points[i].Date), y(points[i])), false, false);
                        drawing = true;
                    }
                    else g.LineTo(new Point(x(points[i].Date), y(points[i])), true, true);
                }
                else drawing = false;
            }
        }
        geometry.Freeze();
        dc.DrawGeometry(null, pen, geometry);
    }

    private void DrawAxes(DrawingContext dc, Rect top, Rect bottom)
    {
        dc.DrawLine(AxisPen, new Point(top.Left, top.Bottom), new Point(top.Right, top.Bottom));
        dc.DrawLine(AxisPen, new Point(bottom.Left, bottom.Bottom), new Point(bottom.Right, bottom.Bottom));
    }

    private void DrawYAxis(DrawingContext dc, Rect plot, double min, double max, double step,
        Func<double, double> y, bool negative)
    {
        var decimals = AxisDecimals(step);
        for (var value = min; value <= max + step * 0.25; value += step)
        {
            var py = y(value);
            if (py < plot.Top - 1 || py > plot.Bottom + 1) continue;
            dc.DrawLine(GridPen, new Point(plot.Left, py), new Point(plot.Right, py));
            var text = (negative ? FormatSigned(value, Math.Max(1, decimals)) : value.ToString("F" + Math.Max(2, decimals), Inv)) + "%";
            var label = Text(text, 9.5, UiPalette.Muted, false);
            dc.DrawText(label, new Point(plot.Left - label.Width - 8, py - label.Height / 2));
        }
    }

    private void DrawBandTitle(DrawingContext dc, Rect plot, string title, string? hint)
    {
        var t = Text(title, 10.5, UiPalette.Freeze("#5D7578"), true);
        dc.DrawText(t, new Point(plot.Left + 7, plot.Top - 16));
        if (hint is not null)
        {
            var h = Text(hint, 9.5, UiPalette.Freeze("#8A9B98"), false);
            dc.DrawText(h, new Point(plot.Left + 12 + t.Width, plot.Top - 15));
        }
    }

    private void DrawXAxis(DrawingContext dc, Rect top, Rect bottom, List<DateTime> ticks, Func<DateTime, double> x)
    {
        var span = ticks.Count > 1 ? (ticks[^1] - ticks[0]).TotalDays : 0;
        var format = span <= 140 ? "MM-dd" : span <= 1100 ? "yyyy-MM" : "yyyy";
        foreach (var tick in ticks)
        {
            var label = Text(tick.ToString(format, Inv), 10, UiPalette.Muted, false);
            var left = Math.Clamp(x(tick) - label.Width / 2, top.Left, top.Right - label.Width);
            dc.DrawText(label, new Point(left, bottom.Bottom + 9));
        }
    }

    private static List<DateTime> BuildXTicks(DateTime start, DateTime end)
    {
        var count = 6;
        var list = new List<DateTime>();
        var span = end - start;
        for (var i = 0; i < count; i++)
        {
            var t = start + TimeSpan.FromTicks((long)(span.Ticks * i / (double)(count - 1)));
            if (!list.Contains(t.Date)) list.Add(t.Date);
        }
        return list;
    }

    private static (double Min, double Max, double Step) ComputeAxis(IReadOnlyList<double> values, bool forceZeroTop)
    {
        if (values.Count == 0) return (0, 1, 0.25);
        var min = values.Min();
        var max = values.Max();
        if (forceZeroTop) max = Math.Max(0, max);
        if (Math.Abs(max - min) < 1e-9) { min -= 1; max += 1; }
        var pad = (max - min) * 0.08;
        min -= pad;
        max += pad;
        if (forceZeroTop) { max = 0; min = Math.Min(min, -0.01); }
        var step = NiceStep((max - min) / 3.0);
        if (forceZeroTop)
        {
            var axisMin = Math.Floor(min / step) * step;
            return (axisMin, 0, step);
        }
        return (Math.Floor(min / step) * step, Math.Ceiling(max / step) * step, step);
    }

    private static double NiceStep(double raw)
    {
        if (raw <= 0 || double.IsNaN(raw) || double.IsInfinity(raw)) return 0.1;
        var exp = Math.Floor(Math.Log10(raw));
        var f = raw / Math.Pow(10, exp);
        var nice = f <= 1 ? 1 : f <= 2 ? 2 : f <= 2.5 ? 2.5 : f <= 5 ? 5 : 10;
        return nice * Math.Pow(10, exp);
    }

    private static int AxisDecimals(double step)
    {
        if (step >= 1) return 0;
        if (step >= 0.1) return 1;
        if (step >= 0.01) return 2;
        if (step >= 0.001) return 3;
        return 4;
    }

    private static StreamGeometry BuildLine(IReadOnlyList<ChartPoint> points, Func<ChartPoint, double> y, Func<DateTime, double> x)
    {
        var geometry = new StreamGeometry();
        using var g = geometry.Open();
        g.BeginFigure(new Point(x(points[0].Date), y(points[0])), false, false);
        for (var i = 1; i < points.Count; i++) g.LineTo(new Point(x(points[i].Date), y(points[i])), true, true);
        geometry.Freeze();
        return geometry;
    }

    private static StreamGeometry BuildArea(IReadOnlyList<ChartPoint> points, Func<ChartPoint, double> y, double baseline, Func<DateTime, double> x)
    {
        var geometry = new StreamGeometry();
        using var g = geometry.Open();
        g.BeginFigure(new Point(x(points[0].Date), baseline), true, true);
        g.LineTo(new Point(x(points[0].Date), y(points[0])), true, true);
        for (var i = 1; i < points.Count; i++) g.LineTo(new Point(x(points[i].Date), y(points[i])), true, true);
        g.LineTo(new Point(x(points[^1].Date), baseline), true, true);
        geometry.Freeze();
        return geometry;
    }

    private static Brush GradientBrush(string from, string to)
    {
        var brush = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(from),
            (Color)ColorConverter.ConvertFromString(to), 90);
        brush.Freeze();
        return brush;
    }

    private FormattedText Text(string text, double size, Brush brush, bool bold)
    {
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        return new FormattedText(text, Chinese, FlowDirection.LeftToRight,
            bold ? SemiBold : Regular, size, brush, dpi);
    }

    private static string FormatSigned(double value, int decimals)
    {
        if (Math.Abs(value) < Math.Pow(10, -decimals) / 2) return (0).ToString("F" + decimals, Inv);
        return (value > 0 ? "+" : "") + value.ToString("F" + decimals, Inv);
    }

    private static Pen FreezePen(string hex, double thickness)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        var pen = new Pen(brush, thickness) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        pen.Freeze();
        return pen;
    }

    private static Pen FreezeDashedPen(string hex, double thickness)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        var pen = new Pen(brush, thickness) { DashStyle = new DashStyle([4.0, 3.0], 0), LineJoin = PenLineJoin.Round };
        pen.Freeze();
        return pen;
    }
}
