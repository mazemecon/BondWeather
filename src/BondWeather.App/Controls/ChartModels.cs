namespace BondWeather.App.Controls;

public enum ChartKind
{
    Cumulative,
    Index,
    Yield,
    Drawdown,
    Spread,
    Temperature,
}

public sealed record ChartPoint(
    DateTime Date,
    double Value,
    double Close,
    double? DailyReturnPct = null,
    double? CumulativeReturnPct = null,
    double? DrawdownPct = null,
    double? RunningPeak = null);
