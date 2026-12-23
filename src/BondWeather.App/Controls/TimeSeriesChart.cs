using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using BondWeather.App.Ui;

namespace BondWeather.App.Controls;

/// <summary>
/// Lightweight, dependency-free line/area chart for up to several thousand points.
/// Supports cumulative-return, index-level and drawdown modes with an interactive
/// crosshair and tooltip. It deliberately uses no third-party chart package.
/// </summary>
public sealed class TimeSeriesChart : FrameworkElement
{
    private const double LeftMargin = 62;
    private const double RightMargin = 20;
    private const double TopMargin = 22;
    private const double BottomMargin = 42;

    private static readonly Typeface Regular =
        new(new FontFamily("Microsoft YaHei UI, Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly Typeface SemiBold =
        new(new FontFamily("Microsoft YaHei UI, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Pen GridPen = FreezePen("#E8EEEA", 1.0);
    private static readonly Pen AxisPen = FreezePen("#B7C5C0", 1.0);
    private static readonly Pen ZeroPen = FreezePen("#AEBDB7", 1.2);
    private static readonly Pen CrosshairPen = FreezeDashedPen("#91A6A0", 1.0);
    private static readonly Pen BaselinePen = FreezeDashedPen("#9FB1AC", 1.0);
    private static readonly Pen ThresholdPen = FreezeDashedPen("#D85742", 1.4);
    private static readonly Pen ColdThresholdPen = FreezeDashedPen("#2E6C9B", 1.5);
    private static readonly Pen ColdCurvePen = CreateColdCurvePen();
    private static readonly Brush ColdZoneFill = UiPalette.Freeze("#265B9BD5");
    private static readonly Brush ColdCurveBrush = UiPalette.Freeze("#3F86C0");
    private static readonly Brush ColdLabelBrush = UiPalette.Freeze("#2B6C9A");
    private static readonly Brush TooltipFill = UiPalette.Freeze("#F3142B37");
    private static readonly Brush TooltipStroke = UiPalette.Freeze("#445E68");
    private static readonly (double Low, double High, Brush Fill)[] TemperatureBands =
    {
        (0, 20, UiPalette.Freeze("#EAF3F9")),
        (20, 40, UiPalette.Freeze("#EAF5F4")),
        (40, 60, UiPalette.Freeze("#F8F5EB")),
        (60, 80, UiPalette.Freeze("#FCF0E5")),
        (80, 100, UiPalette.Freeze("#FBEAE5")),
    };
    private static readonly CultureInfo Chinese = CultureInfo.GetCultureInfo("zh-CN");

    private int _hoverIndex = -1;
    private bool IsCompact => ActualWidth < 360;

    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
        nameof(Points), typeof(IReadOnlyList<ChartPoint>), typeof(TimeSeriesChart),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnPointsChanged));

    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind), typeof(ChartKind), typeof(TimeSeriesChart),
        new FrameworkPropertyMetadata(ChartKind.Cumulative, FrameworkPropertyMetadataOptions.AffectsRender, OnPointsChanged));

    public static readonly DependencyProperty AccentBrushProperty = DependencyProperty.Register(
        nameof(AccentBrush), typeof(Brush), typeof(TimeSeriesChart),
        new FrameworkPropertyMetadata(UiPalette.Accent, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ThresholdPctProperty = DependencyProperty.Register(
        nameof(ThresholdPct), typeof(double), typeof(TimeSeriesChart),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Reference level (previous close for intraday charts); NaN hides the line.</summary>
    public static readonly DependencyProperty BaselineValueProperty = DependencyProperty.Register(
        nameof(BaselineValue), typeof(double), typeof(TimeSeriesChart),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>When false, hovering shows no crosshair and no tooltip popup.</summary>
    public static readonly DependencyProperty ShowHoverTooltipProperty = DependencyProperty.Register(
        nameof(ShowHoverTooltip), typeof(bool), typeof(TimeSeriesChart),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender, OnShowHoverTooltipChanged));

    /// <summary>
    /// User-defined cold threshold (0-100) for temperature charts: the area and curve
    /// below it are drawn blue (cold). NaN or any other <see cref="ChartKind"/> hides it.
    /// </summary>
    public static readonly DependencyProperty ColdThresholdProperty = DependencyProperty.Register(
        nameof(ColdThreshold), typeof(double), typeof(TimeSeriesChart),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender));

    public IReadOnlyList<ChartPoint>? Points
    {
        get => (IReadOnlyList<ChartPoint>?)GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    public ChartKind Kind
    {
        get => (ChartKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public Brush AccentBrush
    {
        get => (Brush)GetValue(AccentBrushProperty);
        set => SetValue(AccentBrushProperty, value);
    }

    public double ThresholdPct
    {
        get => (double)GetValue(ThresholdPctProperty);
        set => SetValue(ThresholdPctProperty, value);
    }

    public double BaselineValue
    {
        get => (double)GetValue(BaselineValueProperty);
        set => SetValue(BaselineValueProperty, value);
    }

    public bool ShowHoverTooltip
    {
        get => (bool)GetValue(ShowHoverTooltipProperty);
        set => SetValue(ShowHoverTooltipProperty, value);
    }

    /// <summary>Custom cold threshold for temperature charts; below it the curve is blue.</summary>
    public double ColdThreshold
    {
        get => (double)GetValue(ColdThresholdProperty);
        set => SetValue(ColdThresholdProperty, value);
    }

    private bool TryGetColdThreshold(out double threshold)
    {
        threshold = ColdThreshold;
        return Kind is ChartKind.Temperature or ChartKind.DividendTemperature
               && !double.IsNaN(threshold) && !double.IsInfinity(threshold)
               && threshold >= 0 && threshold <= 100;
    }

    public TimeSeriesChart()
    {
        ClipToBounds = true;
        SnapsToDevicePixels = true;
        Focusable = false;
        Cursor = Cursors.Cross;
    }

    private static void OnShowHoverTooltipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TimeSeriesChart chart) return;
        var enabled = (bool)e.NewValue;
        chart.Cursor = enabled ? Cursors.Cross : Cursors.Arrow;
        if (!enabled) chart._hoverIndex = -1;
        chart.InvalidateVisual();
    }

    private static void OnPointsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimeSeriesChart chart) chart._hoverIndex = -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var points = Points;
        if (!ShowHoverTooltip || points is null || points.Count == 0) return;
        var plot = PlotRect();
        var pos = e.GetPosition(this);
        if (pos.X < plot.Left - 8 || pos.X > plot.Right + 8 || pos.Y < plot.Top - 8 || pos.Y > plot.Bottom + 12)
        {
            if (_hoverIndex != -1)
            {
                _hoverIndex = -1;
                InvalidateVisual();
            }
            return;
        }
        var ratio = Math.Clamp((pos.X - plot.Left) / Math.Max(1, plot.Width), 0, 1);
        var index = points.Count == 1 ? 0 : (int)Math.Round(ratio * (points.Count - 1));
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            InvalidateVisual();
        }
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoverIndex != -1)
        {
            _hoverIndex = -1;
            InvalidateVisual();
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0 || height <= 0) return;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, width, height));
        var points = Points;
        if (points is null || points.Count == 0)
        {
            var msg = Text("暂无图表数据", 13, UiPalette.Subtle, false);
            dc.DrawText(msg, new Point((width - msg.Width) / 2, (height - msg.Height) / 2));
            return;
        }

        var plot = PlotRect();
        if (plot.Width < 10 || plot.Height < 10) return;
        var accent = AccentBrush ?? UiPalette.Accent;
        var (axisMin, axisMax, step) = ComputeAxis(points);
        double Y(double value) => plot.Top + (axisMax - value) / (axisMax - axisMin) * plot.Height;
        double X(int index) => points.Count == 1
            ? plot.Left + plot.Width / 2
            : plot.Left + plot.Width * index / (points.Count - 1.0);

        if (Kind is ChartKind.Temperature or ChartKind.DividendTemperature)
        {
            DrawTemperatureBands(dc, plot, Y);
            if (TryGetColdThreshold(out var coldZone))
            {
                // Everything below the user's cold threshold is tinted blue.
                var coldY = Y(coldZone);
                if (coldY < plot.Bottom)
                    dc.DrawRectangle(ColdZoneFill, null, new Rect(plot.Left, coldY, plot.Width, plot.Bottom - coldY));
            }
        }
        DrawYAxis(dc, plot, axisMin, axisMax, step, Y);
        DrawXAxis(dc, plot, points, X);
        if (!double.IsNaN(BaselineValue) && !double.IsInfinity(BaselineValue)
            && BaselineValue >= axisMin && BaselineValue <= axisMax)
            DrawBaseline(dc, plot, Y(BaselineValue));

        if (Kind == ChartKind.Cumulative && axisMin < 0 && axisMax > 0)
            dc.DrawLine(ZeroPen, new Point(plot.Left, Y(0)), new Point(plot.Right, Y(0)));

        var baseline = Kind is ChartKind.Index or ChartKind.Yield or ChartKind.Spread or ChartKind.Temperature
                or ChartKind.DividendTemperature
            ? plot.Bottom
            : Y(0);
        baseline = Math.Clamp(baseline, plot.Top, plot.Bottom);
        if (points.Count > 1)
        {
            var area = BuildArea(points, X, Y, baseline);
            var color = (accent as SolidColorBrush)?.Color ?? Color.FromRgb(24, 122, 115);
            var fill = new LinearGradientBrush(
                Color.FromArgb(72, color.R, color.G, color.B),
                Color.FromArgb(4, color.R, color.G, color.B), 90);
            fill.Freeze();
            dc.DrawGeometry(fill, null, area);
        }

        if (Kind == ChartKind.Drawdown)
        {
            DrawDrawdownHighlight(dc, points, X, Y, plot);
            var threshold = -Math.Abs(ThresholdPct);
            if (threshold > axisMin && threshold < axisMax)
            {
                var y = Y(threshold);
                dc.DrawLine(ThresholdPen, new Point(plot.Left, y), new Point(plot.Right, y));
                var label = Text($"回撤阈值 -{Math.Abs(ThresholdPct):0.##}%", 10.5, UiPalette.Danger, true);
                var rect = new Rect(plot.Left + 7, y - label.Height - 3, label.Width + 10, label.Height + 2);
                dc.DrawRectangle(UiPalette.Freeze("#EFFFFFFF"), null, rect);
                dc.DrawText(label, new Point(rect.Left + 5, rect.Top + 1));
            }
        }

        var linePen = new Pen(accent, 2.25)
        {
            LineJoin = PenLineJoin.Round,
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
        };
        linePen.Freeze();
        if (points.Count == 1)
            dc.DrawEllipse(accent, new Pen(Brushes.White, 1.5), new Point(X(0), Y(points[0].Value)), 4, 4);
        else
            dc.DrawGeometry(null, linePen, BuildLine(points, X, Y));

        var lastX = X(points.Count - 1);
        var lastY = Y(points[^1].Value);
        dc.DrawEllipse(Brushes.White, null, new Point(lastX, lastY), 5.2, 5.2);
        dc.DrawEllipse(accent, null, new Point(lastX, lastY), 3.4, 3.4);

        if (TryGetColdThreshold(out var cold))
        {
            DrawColdOverlay(dc, plot, points, X, Y, baseline, cold, lastX, lastY);
        }

        if (_hoverIndex >= 0 && _hoverIndex < points.Count)
            DrawHover(dc, plot, points, _hoverIndex, X, Y, accent);
    }

    /// <summary>
    /// Repaints the part of the area and curve below the cold threshold in blue and
    /// draws the threshold line + label on top.
    /// </summary>
    private void DrawColdOverlay(DrawingContext dc, Rect plot, IReadOnlyList<ChartPoint> points,
        Func<int, double> x, Func<double, double> y, double baseline, double cold, double lastX, double lastY)
    {
        var coldY = y(cold);
        var clipTop = Math.Clamp(coldY, plot.Top, plot.Bottom);
        var height = plot.Bottom - clipTop;
        if (height > 0.5 && coldY < plot.Bottom)
        {
            dc.PushClip(new RectangleGeometry(new Rect(plot.Left - 1, clipTop, plot.Width + 2, height + 1)));
            if (points.Count > 1)
            {
                var areaFill = new LinearGradientBrush(
                    Color.FromArgb(74, 63, 134, 192),
                    Color.FromArgb(6, 63, 134, 192), 90);
                areaFill.Freeze();
                dc.DrawGeometry(areaFill, null, BuildArea(points, x, y, baseline));
                dc.DrawGeometry(null, ColdCurvePen, BuildLine(points, x, y));
            }
            if (points[^1].Value <= cold)
            {
                dc.DrawEllipse(Brushes.White, null, new Point(lastX, lastY), 5.2, 5.2);
                dc.DrawEllipse(ColdCurveBrush, null, new Point(lastX, lastY), 3.4, 3.4);
            }
            dc.Pop();
        }

        dc.DrawLine(ColdThresholdPen, new Point(plot.Left, coldY), new Point(plot.Right, coldY));
        var compact = IsCompact || ActualHeight < 120;
        var text = (compact ? "" : "寒冷刻度 ") + cold.ToString("0.#", CultureInfo.InvariantCulture) + "°";
        var label = Text(text, compact ? 9.5 : 10, ColdLabelBrush, true);
        var labelTop = coldY - label.Height - 2 >= plot.Top + 1 ? coldY - label.Height - 2 : coldY + 2;
        labelTop = Math.Clamp(labelTop, plot.Top + 1, Math.Max(plot.Top + 1, plot.Bottom - label.Height - 1));
        var rect = new Rect(plot.Right - label.Width - 9, labelTop, label.Width + 7, label.Height);
        dc.DrawRectangle(UiPalette.Freeze("#EFFFFFFF"), null, rect);
        dc.DrawText(label, new Point(rect.Left + 3.5, rect.Top));
    }

    private static Pen CreateColdCurvePen()
    {
        var pen = new Pen(UiPalette.Freeze("#3F86C0"), 2.25)
        {
            LineJoin = PenLineJoin.Round,
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
        };
        pen.Freeze();
        return pen;
    }

    private void DrawYAxis(DrawingContext dc, Rect plot, double axisMin, double axisMax, double step, Func<double, double> y)
    {
        var decimals = AxisDecimals(step);
        var tickCount = (int)Math.Round((axisMax - axisMin) / step);
        if (tickCount > 20) tickCount = 20;
        // 估值详情弹窗里的指标曲线很矮（约 66px），纵轴数字会叠在一起：只画水平网格线，不画纵轴文字。
        var showLabels = Kind != ChartKind.Metric;
        for (var i = 0; i <= tickCount; i++)
        {
            var value = axisMin + i * step;
            if (value > axisMax + step * 0.4) break;
            var py = y(value);
            dc.DrawLine(GridPen, new Point(plot.Left, py), new Point(plot.Right, py));
            if (!showLabels) continue;
            var axisFont = IsCompact ? 9.5 : 10.5;
            var label = Kind switch
            {
                ChartKind.Yield or ChartKind.Spread => Text(
                    value.ToString("F" + Math.Max(2, decimals), CultureInfo.InvariantCulture) + "%", axisFont, UiPalette.Muted, false),
                ChartKind.Index => Text(
                    value.ToString("F" + Math.Max(2, decimals), CultureInfo.InvariantCulture), axisFont, UiPalette.Muted, false),
                ChartKind.Temperature or ChartKind.DividendTemperature => Text(
                    value.ToString("F0", CultureInfo.InvariantCulture) + "°", axisFont, UiPalette.Muted, false),
                _ => Text(value.ToString("F" + decimals, CultureInfo.InvariantCulture) + "%", axisFont, UiPalette.Muted, false),
            };
            dc.DrawText(label, new Point(plot.Left - label.Width - 9, py - label.Height / 2));
        }
        dc.DrawLine(AxisPen, new Point(plot.Left, plot.Bottom), new Point(plot.Right, plot.Bottom));
    }

    private void DrawXAxis(DrawingContext dc, Rect plot, IReadOnlyList<ChartPoint> points, Func<int, double> x)
    {
        var span = points[^1].Date - points[0].Date;
        var compact = IsCompact;
        var intraday = IsIntradaySpan(points, span);
        var format = intraday
            ? "HH:mm"
            : span.TotalDays <= 140
                ? "MM-dd"
                : span.TotalDays <= 1000 ? (compact ? "yy-MM" : "yyyy-MM") : (compact ? "yy" : "yyyy");
        var tickCount = compact ? 3 : 5;
        var indices = new List<int>();
        for (var i = 0; i < tickCount; i++)
        {
            var index = points.Count == 1 ? 0 : (int)Math.Round(i * (points.Count - 1) / (double)(tickCount - 1));
            if (!indices.Contains(index)) indices.Add(index);
        }
        foreach (var index in indices)
        {
            var label = Text(points[index].Date.ToString(format, CultureInfo.InvariantCulture), compact ? 9.5 : 10.5, UiPalette.Muted, false);
            var left = Math.Clamp(x(index) - label.Width / 2, plot.Left, plot.Right - label.Width);
            dc.DrawText(label, new Point(left, plot.Bottom + 10));
        }
    }

    private static bool IsIntradaySpan(IReadOnlyList<ChartPoint> points, TimeSpan span) =>
        span.TotalDays < 1
        && (points[0].Date.TimeOfDay != TimeSpan.Zero || points[^1].Date.TimeOfDay != TimeSpan.Zero);

    private void DrawBaseline(DrawingContext dc, Rect plot, double y)
    {
        dc.DrawLine(BaselinePen, new Point(plot.Left, y), new Point(plot.Right, y));
        var label = Text("昨收 " + BaselineValue.ToString("F2", CultureInfo.InvariantCulture), 9.5, UiPalette.Muted, false);
        var top = y - label.Height - 1 >= plot.Top + 1 ? y - label.Height - 1 : y + 1;
        var rect = new Rect(plot.Right - label.Width - 6, top, label.Width + 4, label.Height);
        dc.DrawRectangle(UiPalette.Freeze("#EFFFFFFF"), null, rect);
        dc.DrawText(label, new Point(rect.Left + 2, rect.Top));
    }

    private void DrawDrawdownHighlight(DrawingContext dc, IReadOnlyList<ChartPoint> points, Func<int, double> x, Func<double, double> y, Rect plot)
    {
        var threshold = -Math.Abs(ThresholdPct);
        var pen = FreezePen("#D5533F", 2.8);
        var geometry = new StreamGeometry();
        var drawing = false;
        using (var g = geometry.Open())
        {
            for (var i = 0; i < points.Count; i++)
            {
                var below = points[i].Value <= threshold + 1e-9;
                if (below)
                {
                    if (!drawing)
                    {
                        g.BeginFigure(new Point(x(i), y(points[i].Value)), false, false);
                        drawing = true;
                    }
                    else
                    {
                        g.LineTo(new Point(x(i), y(points[i].Value)), true, true);
                    }
                }
                else
                {
                    drawing = false;
                }
            }
        }
        geometry.Freeze();
        dc.DrawGeometry(null, pen, geometry);
    }

    private static StreamGeometry BuildLine(IReadOnlyList<ChartPoint> points, Func<int, double> x, Func<double, double> y)
    {
        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            g.BeginFigure(new Point(x(0), y(points[0].Value)), false, false);
            for (var i = 1; i < points.Count; i++)
                g.LineTo(new Point(x(i), y(points[i].Value)), true, true);
        }
        geometry.Freeze();
        return geometry;
    }

    private static StreamGeometry BuildArea(IReadOnlyList<ChartPoint> points, Func<int, double> x, Func<double, double> y, double baseline)
    {
        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            g.BeginFigure(new Point(x(0), baseline), true, true);
            g.LineTo(new Point(x(0), y(points[0].Value)), true, true);
            for (var i = 1; i < points.Count; i++)
                g.LineTo(new Point(x(i), y(points[i].Value)), true, true);
            g.LineTo(new Point(x(points.Count - 1), baseline), true, true);
        }
        geometry.Freeze();
        return geometry;
    }

    private void DrawHover(DrawingContext dc, Rect plot, IReadOnlyList<ChartPoint> points, int index,
        Func<int, double> x, Func<double, double> y, Brush accent)
    {
        var px = x(index);
        var py = y(points[index].Value);
        dc.DrawLine(CrosshairPen, new Point(px, plot.Top), new Point(px, plot.Bottom));
        dc.DrawEllipse(Brushes.White, null, new Point(px, py), 6.2, 6.2);
        dc.DrawEllipse(accent, null, new Point(px, py), 4.2, 4.2);

        var p = points[index];
        var span = points[^1].Date - points[0].Date;
        var intraday = IsIntradaySpan(points, span);
        var lines = new List<(string Label, string Value)>();
        if (Kind == ChartKind.Yield)
        {
            lines.Add(("10年国债收益率", p.Value.ToString("F3", CultureInfo.InvariantCulture) + "%"));
            if (p.DailyReturnPct is not null)
                lines.Add(("较前日", FormatSigned(p.DailyReturnPct.Value, 1) + "BP"));
        }
        else if (Kind == ChartKind.Spread)
        {
            lines.Add(("股债利差", p.Value.ToString("F2", CultureInfo.InvariantCulture) + "%"));
            lines.Add(("沪深300 PE", p.Close.ToString("F2", CultureInfo.InvariantCulture)));
            lines.Add(("10年国债", p.DailyReturnPct is null
                ? "--"
                : p.DailyReturnPct.Value.ToString("F3", CultureInfo.InvariantCulture) + "%"));
            lines.Add(("股债性价比", p.CumulativeReturnPct is null
                ? "--"
                : p.CumulativeReturnPct.Value.ToString("F2", CultureInfo.InvariantCulture) + " 倍"));
        }
        else if (Kind == ChartKind.Drawdown)
        {
            lines.Add(("回撤", FormatSigned(p.DrawdownPct ?? p.Value, 2) + "%"));
            lines.Add(("指数", p.Close.ToString("F4", CultureInfo.InvariantCulture)));
            lines.Add(("前高", (p.RunningPeak ?? 0).ToString("F4", CultureInfo.InvariantCulture)));
        }
        else if (Kind == ChartKind.Temperature)
        {
            lines.Add((p.TooltipLabel ?? "债市温度", p.Value.ToString("F1", CultureInfo.InvariantCulture) + "°"));
            lines.Add(("所处区间", TemperatureZone(p.Value)));
        }
        else if (Kind == ChartKind.DividendTemperature)
        {
            lines.Add((p.TooltipLabel ?? "红利温度", p.Value.ToString("F1", CultureInfo.InvariantCulture) + "°"));
            lines.Add(("所处区间", DividendZone(p.Value)));
        }
        else if (Kind == ChartKind.Metric)
        {
            lines.Add((p.TooltipLabel ?? "数值", p.TooltipValue ?? p.Value.ToString("F2", CultureInfo.InvariantCulture)));
        }
        else if (Kind == ChartKind.Index && intraday)
        {
            lines.Add((p.TooltipLabel ?? "指数", p.TooltipValue ?? p.Value.ToString("F2", CultureInfo.InvariantCulture)));
            lines.Add(("涨跌", p.DailyReturnPct is null ? "--" : FormatSigned(p.DailyReturnPct.Value, 2) + "%"));
            if (!double.IsNaN(BaselineValue) && !double.IsInfinity(BaselineValue))
                lines.Add(("昨收", BaselineValue.ToString("F2", CultureInfo.InvariantCulture)));
        }
        else
        {
            lines.Add((p.TooltipLabel ?? "指数", p.TooltipValue ?? p.Close.ToString("F4", CultureInfo.InvariantCulture)));
            lines.Add(("当日", p.DailyReturnPct is null ? "--" : FormatSigned(p.DailyReturnPct.Value, 2) + "%"));
            lines.Add(("区间累计", p.CumulativeReturnPct is null ? "--" : FormatSigned(p.CumulativeReturnPct.Value, 2) + "%"));
        }

        var dateText = intraday
            ? p.Date.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture)
            : p.Date.ToString("yyyy-MM-dd ddd", Chinese);
        var dateFormatted = Text(dateText, 10.5, UiPalette.Gold, true);
        var formatted = lines.Select(l => (Label: Text(l.Label, 10.5, UiPalette.Freeze("#B7C8CC"), false),
            Value: Text(l.Value, 10.5, Brushes.White, true))).ToList();
        var contentWidth = Math.Max(dateFormatted.Width, formatted.Max(l => l.Label.Width + l.Value.Width + 16));
        var boxWidth = contentWidth + 22;
        var boxHeight = 12 + dateFormatted.Height + 3 + formatted.Count * 20;
        var left = px + 14;
        if (left + boxWidth > plot.Right) left = px - 14 - boxWidth;
        left = Math.Clamp(left, plot.Left + 2, Math.Max(plot.Left + 2, plot.Right - boxWidth - 2));
        var top = Math.Clamp(py - boxHeight / 2, plot.Top + 2, Math.Max(plot.Top + 2, plot.Bottom - boxHeight - 2));
        var box = new Rect(left, top, boxWidth, boxHeight);
        dc.DrawRoundedRectangle(TooltipFill, new Pen(TooltipStroke, 1), box, 9, 9);
        dc.DrawText(dateFormatted, new Point(left + 11, top + 8));
        var cy = top + 8 + dateFormatted.Height + 3;
        foreach (var (label, value) in formatted)
        {
            dc.DrawText(label, new Point(left + 11, cy));
            dc.DrawText(value, new Point(left + boxWidth - value.Width - 11, cy));
            cy += 20;
        }
    }

    private (double Min, double Max, double Step) ComputeAxis(IReadOnlyList<ChartPoint> points)
    {
        if (Kind == ChartKind.Temperature) return (0, 100, 20);
        if (Kind == ChartKind.DividendTemperature) return (0, 100, 50);
        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;
        foreach (var point in points)
        {
            if (double.IsNaN(point.Value) || double.IsInfinity(point.Value)) continue;
            if (point.Value < min) min = point.Value;
            if (point.Value > max) max = point.Value;
        }
        if (double.IsInfinity(min)) { min = 0; max = 1; }
        if (Kind == ChartKind.Index && !double.IsNaN(BaselineValue) && !double.IsInfinity(BaselineValue))
        {
            if (BaselineValue < min) min = BaselineValue;
            if (BaselineValue > max) max = BaselineValue;
        }
        var originalMin = min;
        var originalMax = max;
        if (Kind == ChartKind.Drawdown)
        {
            max = Math.Max(0, max);
            if (min > -0.01) min = -0.05;
        }
        if (Kind == ChartKind.Cumulative)
        {
            min = Math.Min(0, min);
            max = Math.Max(0, max);
        }
        if (Math.Abs(max - min) < 1e-12) { min -= 1; max += 1; }
        var padding = (max - min) * 0.07;
        min -= padding;
        max += padding;
        if (Kind is ChartKind.Cumulative or ChartKind.Drawdown) min = Math.Min(min, -0.01);
        var step = NiceNumber((max - min) / 4, true);
        var axisMin = Math.Floor(min / step) * step;
        var axisMax = Math.Ceiling(max / step) * step;
        // For cumulative returns and drawdowns, keep zero as a clean boundary
        // instead of padding into an entire unused negative / positive band.
        if (Kind is ChartKind.Cumulative or ChartKind.Drawdown)
        {
            var dataRange = Math.Max(1e-9, originalMax - originalMin);
            if (originalMin >= -1e-12 || (Kind == ChartKind.Cumulative && originalMin >= -0.02 * dataRange))
                axisMin = 0;
            if (originalMax <= 1e-12 || (Kind == ChartKind.Cumulative && originalMax <= 0.02 * dataRange))
                axisMax = 0;
        }
        if (axisMax - axisMin < step) axisMax = axisMin + step;
        return (axisMin, axisMax, step);
    }

    private static double NiceNumber(double range, bool round)
    {
        if (range <= 0 || double.IsNaN(range) || double.IsInfinity(range)) return 1;
        var exponent = Math.Floor(Math.Log10(range));
        var fraction = range / Math.Pow(10, exponent);
        double nice;
        if (round)
        {
            nice = fraction < 1.5 ? 1 : fraction < 3 ? 2 : fraction < 4.5 ? 2.5 : fraction < 7 ? 5 : 10;
        }
        else
        {
            nice = fraction <= 1 ? 1 : fraction <= 2 ? 2 : fraction <= 2.5 ? 2.5 : fraction <= 5 ? 5 : 10;
        }
        return nice * Math.Pow(10, exponent);
    }

    private static int AxisDecimals(double step)
    {
        if (step >= 1) return 0;
        if (step >= 0.1) return 1;
        if (step >= 0.01) return 2;
        if (step >= 0.001) return 3;
        return 4;
    }

    private Rect PlotRect()
    {
        var compact = IsCompact;
        var left = compact ? 48.0 : LeftMargin;
        var right = compact ? 11.0 : RightMargin;
        if (Kind == ChartKind.Metric)
        {
            // 指标曲线不画纵轴文字，左侧只留少量内边距，让曲线横向铺满。
            var top = compact ? 8.0 : 10.0;
            var bottom = compact ? 22.0 : 26.0;
            var metricLeft = compact ? 8.0 : 12.0;
            return new Rect(metricLeft, top,
                Math.Max(1, ActualWidth - metricLeft - right),
                Math.Max(1, ActualHeight - top - bottom));
        }
        if (Kind == ChartKind.DividendTemperature)
        {
            // Slim sparkline-like band: keep room for the y-axis and a single x-axis label row.
            var top = compact ? 8.0 : 10.0;
            var bottom = compact ? 22.0 : 26.0;
            return new Rect(left, top,
                Math.Max(1, ActualWidth - left - right),
                Math.Max(1, ActualHeight - top - bottom));
        }
        var topMargin = compact ? 13.0 : TopMargin;
        var bottomMargin = compact ? 32.0 : BottomMargin;
        return new Rect(left, topMargin,
            Math.Max(1, ActualWidth - left - right),
            Math.Max(1, ActualHeight - topMargin - bottomMargin));
    }

    private FormattedText Text(string text, double size, Brush brush, bool bold)
    {
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var formatted = new FormattedText(text, Chinese, FlowDirection.LeftToRight,
            bold ? SemiBold : Regular, size, brush, dpi);
        return formatted;
    }

    private static void DrawTemperatureBands(DrawingContext dc, Rect plot, Func<double, double> y)
    {
        // Zone tints: 冰点 0-20 / 偏冷 20-40 / 中性 40-60 / 偏热 60-80 / 过热 80-100.
        foreach (var (low, high, fill) in TemperatureBands)
        {
            var top = y(high);
            var bottom = y(low);
            dc.DrawRectangle(fill, null, new Rect(plot.Left, top, plot.Width, Math.Max(0, bottom - top)));
        }
    }

    private static string DividendZone(double score) => score switch
    {
        < 20 => "冰点 · 极度低估",
        < 40 => "偏冷 · 低估",
        < 60 => "中性",
        < 80 => "偏热 · 高估",
        _ => "过热 · 极度高估",
    };

    private static string TemperatureZone(double score) => score switch
    {
        < 20 => "冰点 · 低估",
        < 40 => "偏冷 · 偏低",
        < 60 => "中性 · 均衡",
        < 80 => "偏热 · 偏高",
        _ => "过热 · 高估",
    };

    private static string FormatSigned(double value, int decimals)
    {
        if (Math.Abs(value) < Math.Pow(10, -decimals) / 2) return (0).ToString("F" + decimals, CultureInfo.InvariantCulture);
        return (value > 0 ? "+" : "") + value.ToString("F" + decimals, CultureInfo.InvariantCulture);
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
        var pen = new Pen(brush, thickness)
        {
            DashStyle = new DashStyle([4.0, 3.0], 0),
            LineJoin = PenLineJoin.Round,
        };
        pen.Freeze();
        return pen;
    }
}
