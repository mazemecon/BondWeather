using BondWeather.Core.Models;

namespace BondWeather.Core.Analytics;

/// <summary>
/// Valuation and temperature entry point for the 成长 page.
///
/// Framework stage: the growth section currently reuses the 红利 six-indicator
/// engine (same indicators, weights, scoring directions and 10-year rolling window)
/// as a placeholder default so the page, charts and thermometer work end to end.
/// Once the growth-specific indicators and weights are decided, replace the bodies
/// below with the dedicated implementation — the view model only talks to this
/// facade, so no UI code has to change.
///
/// Placeholder profile (identical to 红利 v1.24.0):
///   股息率 25, PE 25, 股债利差 20, PB 20, 估值位置 5, 年线偏离率 5 (sum = 100)
/// </summary>
public static class GrowthValuationAnalytics
{
    public const string ZoneUnavailable = DividendValuationAnalytics.ZoneUnavailable;
    public const string ZoneUnavailableLabel = DividendValuationAnalytics.ZoneUnavailableLabel;

    public const double WeightValuationPosition = DividendValuationAnalytics.WeightValuationPosition;
    public const double WeightDividendYield = DividendValuationAnalytics.WeightDividendYield;
    public const double WeightSpread = DividendValuationAnalytics.WeightSpread;
    public const double WeightMaDeviation = DividendValuationAnalytics.WeightMaDeviation;
    public const double WeightPe = DividendValuationAnalytics.WeightPe;
    public const double WeightPb = DividendValuationAnalytics.WeightPb;

    public const double PeScale = DividendValuationAnalytics.PeScale;
    public const double MaScalePct = DividendValuationAnalytics.MaScalePct;
    public const int PercentileYears = DividendValuationAnalytics.PercentileYears;
    public const int MaWindow = DividendValuationAnalytics.MaWindow;
    public const double MinimumWeightForTemperature = DividendValuationAnalytics.MinimumWeightForTemperature;

    /// <summary>Indicator keys / names / base weights, ordered by descending weight.</summary>
    public static readonly IReadOnlyList<(string Key, string Name, double Weight)> ComponentCatalog =
        DividendValuationAnalytics.ComponentCatalog;

    /// <summary>Build the derived metrics and temperature of one growth index.</summary>
    public static DividendValuationMetrics Evaluate(
        DividendIndexInfo info,
        DividendValuationRaw? raw,
        IReadOnlyList<DividendIndexPoint> prices,
        IReadOnlyList<GovernmentYieldPoint> yields) =>
        DividendValuationAnalytics.Evaluate(info, raw, prices, yields);

    /// <summary>Average the index temperatures, weighting each index by its available indicator weight.</summary>
    public static DividendTemperatureSummary Summarize(IReadOnlyList<DividendValuationMetrics> metrics) =>
        DividendValuationAnalytics.Summarize(metrics);

    /// <summary>Daily history of the composite 成长温度计.</summary>
    public static List<DividendMetricPoint> BuildCompositeHistory(IReadOnlyList<DividendValuationMetrics> metrics) =>
        DividendValuationAnalytics.BuildCompositeHistory(metrics);

    public static string ZoneKeyFor(double? temperature) => DividendValuationAnalytics.ZoneKeyFor(temperature);

    public static string ZoneLabelFor(string zoneKey) => DividendValuationAnalytics.ZoneLabelFor(zoneKey);

    public static string WindowLabel(DateTime? start, DateTime? end) =>
        DividendValuationAnalytics.WindowLabel(start, end);
}
