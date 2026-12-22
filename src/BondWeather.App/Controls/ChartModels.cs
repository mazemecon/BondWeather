namespace BondWeather.App.Controls;

public enum ChartKind
{
    Cumulative,
    Index,
    Yield,
    Drawdown,
    Spread,
    Temperature,
    /// <summary>0-100° index temperature history: fixed 0-100 axis (0/50/100 ticks) and zone bands.</summary>
    DividendTemperature,
    /// <summary>Generic dated valuation series (PE / PB / ROE / dividend yield / ...).</summary>
    Metric,
}

public sealed record ChartPoint(
    DateTime Date,
    double Value,
    double Close,
    double? DailyReturnPct = null,
    double? CumulativeReturnPct = null,
    double? DrawdownPct = null,
    double? RunningPeak = null,
    /// <summary>Hover tooltip label for <see cref="ChartKind.Metric"/> (defaults to “数值”).</summary>
    string? TooltipLabel = null,
    /// <summary>Preformatted hover value for <see cref="ChartKind.Metric"/>.</summary>
    string? TooltipValue = null);
