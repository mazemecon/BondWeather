using BondWeather.Core.Models;

namespace BondWeather.Core.Analytics;

/// <summary>One gold valuation indicator with its current percentile, heat score and full series.</summary>
public sealed record GoldIndicatorResult(
    string Key,
    double Weight,
    double EffectiveWeight,
    double Value,
    double Percentile,
    double HeatScore,
    bool Invert,
    DateTime LatestDate,
    DateTime WindowStart,
    int SampleCount,
    double WindowMin,
    double WindowMedian,
    double WindowMax,
    IReadOnlyList<GoldIndicatorPoint> Series);

public sealed record GoldValuationResult(
    DateTime AsOfDate,
    double? Temperature,
    IReadOnlyList<GoldIndicatorResult> Indicators,
    int WindowYears)
{
    public bool HasScore => Temperature is not null;

    public GoldIndicatorResult? Find(string key) => Indicators.FirstOrDefault(x => x.Key == key);
}

/// <summary>
/// Transparent gold valuation model (金价温度计 / 黄金估值):
///  1. 美债实际利率 (10Y TIPS real yield, 30%)  — lower real yield = hotter (invert).
///  2. 美元指数 DXY (20%)                       — weaker dollar = hotter (invert).
///  3. 金油比 (spot gold / WTI, 10%)            — higher ratio = gold richer vs oil = hotter.
///  4. 金铜比 (spot gold / COMEX copper, 10%)   — higher ratio = gold richer vs copper = hotter.
///  5. 中国央行购金 (monthly net change, 15%)   — heavier official buying = hotter.
///  6. 美国 EPU (monthly, 15%)                  — higher policy uncertainty = hotter.
/// Every indicator is ranked inside a rolling 10-year window (or all available data
/// when shorter). Heat score = percentile for “越高越热” indicators and 100 −
/// percentile for “越低越热” indicators; the composite temperature is the fixed
/// weighted average (renormalised when an indicator is unavailable).
/// </summary>
public static class GoldValuationAnalytics
{
    public const int WindowYears = 10;
    public const int MinDailySamples = 250;
    public const int MinMonthlySamples = 60;
    public const double RealYieldWeight = 0.30;
    public const double DollarIndexWeight = 0.20;
    public const double GoldOilWeight = 0.10;
    public const double GoldCopperWeight = 0.10;
    public const double CentralBankWeight = 0.15;
    public const double EpuWeight = 0.15;

    private const int MaxStaleDailyDays = 14;
    private const int MaxStaleMonthlyDays = 75;

    private sealed record IndicatorSpec(
        string Key,
        double Weight,
        bool Invert,
        bool Monthly,
        IReadOnlyList<GoldIndicatorPoint> Series);

    private sealed record RollingHeat(DateTime Date, double Heat);

    /// <summary>Percentile rank of <paramref name="value"/> within <paramref name="values"/> (0-100, mid-rank on ties).</summary>
    public static double PercentileRank(IReadOnlyList<double> values, double value)
    {
        if (values.Count == 0) return double.NaN;
        var below = 0;
        var equal = 0;
        foreach (var item in values)
        {
            if (item < value - 1e-12) below++;
            else if (Math.Abs(item - value) <= 1e-12) equal++;
        }
        return (below + 0.5 * equal) / values.Count * 100.0;
    }

    public static ValuationZone ZoneForTemperature(double score) => score switch
    {
        < 20 => ValuationZone.Frozen,
        < 40 => ValuationZone.Cool,
        < 60 => ValuationZone.Neutral,
        < 80 => ValuationZone.Warm,
        _ => ValuationZone.Overheated,
    };

    public static GoldValuationResult Analyze(GoldInputs inputs)
    {
        var specs = BuildSpecs(inputs);
        var asOfDate = ResolveAsOfDate(inputs, specs);
        if (asOfDate == default)
            return new GoldValuationResult(default, null, [], WindowYears);

        var results = new List<GoldIndicatorResult>();
        foreach (var spec in specs)
        {
            var built = BuildIndicator(spec, asOfDate);
            if (built is not null) results.Add(built);
        }
        if (results.Count == 0)
            return new GoldValuationResult(asOfDate, null, [], WindowYears);

        var weightSum = results.Sum(x => x.Weight);
        if (weightSum <= 0) return new GoldValuationResult(asOfDate, null, [], WindowYears);
        var normalized = new List<GoldIndicatorResult>(results.Count);
        var score = 0.0;
        foreach (var item in results)
        {
            var effective = item.Weight / weightSum;
            normalized.Add(item with { EffectiveWeight = effective });
            score += effective * item.HeatScore;
        }
        return new GoldValuationResult(asOfDate, Math.Clamp(score, 0, 100), normalized, WindowYears);
    }

    /// <summary>
    /// Daily history of the composite gold temperature: each indicator is ranked in
    /// its own trailing 10-year window (at least 1 year of daily / 5 years of monthly
    /// observations) and weighted with the same fixed weights. History starts when all
    /// six indicators have a score.
    /// </summary>
    public static List<ThermometerHistoryPoint> BuildHistory(GoldInputs inputs)
    {
        var specs = BuildSpecs(inputs);
        if (specs.Count == 0 || specs.Any(s => s.Series.Count == 0)) return [];
        var rolling = new Dictionary<string, List<RollingHeat>>(StringComparer.Ordinal);
        var staleDays = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var spec in specs)
        {
            var minSamples = spec.Monthly ? MinMonthlySamples : MinDailySamples;
            rolling[spec.Key] = BuildRollingHeat(spec.Series, spec.Invert, minSamples);
            staleDays[spec.Key] = spec.Monthly ? MaxStaleMonthlyDays : MaxStaleDailyDays;
        }
        if (rolling.Values.Any(x => x.Count == 0)) return [];

        var goldDates = Normalize(inputs.GoldDaily.Select(p => new GoldIndicatorPoint(p.Date, p.Close))).ToList();
        if (goldDates.Count == 0)
        {
            // Fall back to the union of all rolling dates if gold daily is unavailable.
            goldDates = rolling.Values.SelectMany(x => x.Select(r => new GoldIndicatorPoint(r.Date, 0)))
                .GroupBy(x => x.Date).Select(g => g.First()).OrderBy(x => x.Date).ToList();
        }

        var history = new List<ThermometerHistoryPoint>();
        var started = false;
        foreach (var point in goldDates)
        {
            var date = point.Date.Date;
            var sumWeight = 0.0;
            var weighted = 0.0;
            var missing = false;
            foreach (var spec in specs)
            {
                var latest = FindLatestAtOrBefore(rolling[spec.Key], date, staleDays[spec.Key]);
                if (latest is null)
                {
                    missing = true;
                    if (started) continue;
                    break;
                }
                sumWeight += spec.Weight;
                weighted += latest.Heat * spec.Weight;
            }
            if (!started)
            {
                if (missing || sumWeight <= 0) continue;
                started = true;
            }
            if (sumWeight <= 0) continue;
            history.Add(new ThermometerHistoryPoint(date, Math.Clamp(weighted / sumWeight, 0, 100)));
        }
        return history;
    }

    private static List<IndicatorSpec> BuildSpecs(GoldInputs inputs)
    {
        var gold = Normalize(inputs.GoldDaily.Select(p => new GoldIndicatorPoint(p.Date, p.Close)));
        var oil = Normalize(inputs.WtiOil);
        var copper = Normalize(inputs.Copper);
        return
        [
            new IndicatorSpec(GoldIndicatorKeys.RealYield, RealYieldWeight, true, false,
                Normalize(inputs.RealYield).Where(p => p.Value > -10 && p.Value < 25).ToList()),
            new IndicatorSpec(GoldIndicatorKeys.DollarIndex, DollarIndexWeight, true, false,
                Normalize(inputs.DollarIndex).Where(p => p.Value > 0).ToList()),
            new IndicatorSpec(GoldIndicatorKeys.GoldOilRatio, GoldOilWeight, false, false,
                BuildRatio(gold, oil)),
            new IndicatorSpec(GoldIndicatorKeys.GoldCopperRatio, GoldCopperWeight, false, false,
                BuildRatio(gold, copper)),
            new IndicatorSpec(GoldIndicatorKeys.CentralBankBuying, CentralBankWeight, false, true,
                BuildNetPurchases(inputs.GoldReserves)),
            new IndicatorSpec(GoldIndicatorKeys.UsEpu, EpuWeight, false, true,
                Normalize(inputs.UsEpu).Where(p => p.Value > 0).ToList()),
        ];
    }

    private static DateTime ResolveAsOfDate(GoldInputs inputs, IReadOnlyList<IndicatorSpec> specs)
    {
        var dates = new List<DateTime>();
        if (inputs.GoldDaily.Count > 0) dates.Add(inputs.GoldDaily.Max(p => p.Date.Date));
        foreach (var spec in specs)
            if (spec.Series.Count > 0) dates.Add(spec.Series.Max(p => p.Date.Date));
        return dates.Count == 0 ? default : dates.Max();
    }

    private static GoldIndicatorResult? BuildIndicator(IndicatorSpec spec, DateTime asOfDate)
    {
        var ordered = spec.Series.Where(p => p.Date.Date <= asOfDate).ToList();
        if (ordered.Count == 0) return null;
        var latest = ordered[^1];
        var maxStale = spec.Monthly ? MaxStaleMonthlyDays : MaxStaleDailyDays;
        if ((asOfDate - latest.Date.Date).TotalDays > maxStale) return null;
        var windowStart = latest.Date.Date.AddYears(-WindowYears);
        var window = ordered.Where(p => p.Date.Date >= windowStart).Select(p => p.Value).ToList();
        var minSamples = spec.Monthly ? MinMonthlySamples : MinDailySamples;
        if (window.Count < minSamples) return null;

        var percentile = PercentileRank(window, latest.Value);
        var heat = Math.Clamp(spec.Invert ? 100.0 - percentile : percentile, 0, 100);
        var sorted = window.OrderBy(x => x).ToList();
        return new GoldIndicatorResult(
            spec.Key,
            spec.Weight,
            spec.Weight,
            latest.Value,
            percentile,
            heat,
            spec.Invert,
            latest.Date.Date,
            windowStart,
            sorted.Count,
            sorted[0],
            MedianSorted(sorted),
            sorted[^1],
            ordered);
    }

    private static double MedianSorted(IReadOnlyList<double> sorted)
    {
        if (sorted.Count == 0) return double.NaN;
        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2.0;
    }

    private static List<GoldIndicatorPoint> Normalize(IEnumerable<GoldIndicatorPoint>? series)
    {
        if (series is null) return [];
        return series
            .Where(p => !double.IsNaN(p.Value) && !double.IsInfinity(p.Value))
            .GroupBy(p => p.Date.Date)
            .Select(g => new GoldIndicatorPoint(g.Key, g.OrderBy(x => x.Date).Last().Value))
            .OrderBy(p => p.Date)
            .ToList();
    }

    private static List<GoldIndicatorPoint> BuildRatio(
        IReadOnlyList<GoldIndicatorPoint> numerator, IReadOnlyList<GoldIndicatorPoint> denominator)
    {
        var result = new List<GoldIndicatorPoint>();
        if (numerator.Count == 0 || denominator.Count == 0) return result;
        var denom = denominator
            .GroupBy(p => p.Date.Date)
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Date).Last().Value);
        foreach (var point in numerator)
        {
            if (!denom.TryGetValue(point.Date.Date, out var d) || d <= 0) continue;
            result.Add(new GoldIndicatorPoint(point.Date.Date, point.Value / d));
        }
        return result;
    }

    private static List<GoldIndicatorPoint> BuildNetPurchases(IEnumerable<GoldIndicatorPoint>? reserves)
    {
        var levels = Normalize(reserves);
        var result = new List<GoldIndicatorPoint>();
        for (var i = 1; i < levels.Count; i++)
        {
            var prev = levels[i - 1];
            var cur = levels[i];
            var monthGap = (cur.Date.Year - prev.Date.Year) * 12 + (cur.Date.Month - prev.Date.Month);
            if (monthGap != 1) continue;
            result.Add(new GoldIndicatorPoint(cur.Date.Date, Math.Round(cur.Value - prev.Value, 2)));
        }
        return result;
    }

    private static List<RollingHeat> BuildRollingHeat(
        IReadOnlyList<GoldIndicatorPoint> series, bool invert, int minSamples)
    {
        var ordered = Normalize(series);
        var result = new List<RollingHeat>(ordered.Count);
        if (ordered.Count == 0) return result;
        var values = ordered.Select(p => p.Value).ToList();
        var distinct = values.Distinct().OrderBy(v => v).ToList();
        var ranks = new int[values.Count];
        for (var i = 0; i < values.Count; i++)
            ranks[i] = LowerBound(distinct, values[i]) + 1;
        var bit = new int[distinct.Count + 1];

        void Add(int index, int delta)
        {
            for (var i = index; i < bit.Length; i += i & -i) bit[i] += delta;
        }

        int Prefix(int index)
        {
            var sum = 0;
            for (var i = index; i > 0; i -= i & -i) sum += bit[i];
            return sum;
        }

        var start = 0;
        for (var i = 0; i < ordered.Count; i++)
        {
            Add(ranks[i], 1);
            var windowStart = ordered[i].Date.Date.AddYears(-WindowYears);
            while (start <= i && ordered[start].Date.Date < windowStart)
            {
                Add(ranks[start], -1);
                start++;
            }
            var count = i - start + 1;
            if (count < minSamples) continue;
            var less = Prefix(ranks[i] - 1);
            var equal = Prefix(ranks[i]) - less;
            var percentile = (less + 0.5 * equal) / count * 100.0;
            var heat = Math.Clamp(invert ? 100.0 - percentile : percentile, 0, 100);
            result.Add(new RollingHeat(ordered[i].Date.Date, heat));
        }
        return result;
    }

    private static int LowerBound(IReadOnlyList<double> sorted, double value)
    {
        var lo = 0;
        var hi = sorted.Count;
        while (lo < hi)
        {
            var mid = (lo + hi) / 2;
            if (sorted[mid] < value) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }

    private static RollingHeat? FindLatestAtOrBefore(List<RollingHeat> points, DateTime date, int maxStaleDays)
    {
        var lo = 0;
        var hi = points.Count - 1;
        var found = -1;
        while (lo <= hi)
        {
            var mid = (lo + hi) / 2;
            if (points[mid].Date <= date)
            {
                found = mid;
                lo = mid + 1;
            }
            else hi = mid - 1;
        }
        if (found < 0) return null;
        var point = points[found];
        return (date.Date - point.Date).TotalDays > maxStaleDays ? null : point;
    }
}
