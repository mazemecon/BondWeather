namespace BondWeather.App.Controls;

public enum ChartKind
{
    Cumulative,
    Index,
    Yield,
    Drawdown,
    Spread,
    Temperature,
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
