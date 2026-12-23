using BondWeather.Core.Models;

namespace BondWeather.Core.Analytics;

public enum GoldFrequency
{
    Daily,
    Weekly,
    Monthly,
    Quarterly,
}

/// <summary>One gold valuation indicator with its current percentile, heat score and full series.</summary>
public sealed record GoldIndicatorResult(
    string Key,
    double Weight,
    double EffectiveWeight,
    double Value,
    double Percentile,
    double HeatScore,
    bool Invert,
    GoldFrequency Frequency,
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
/// Transparent three-layer gold valuation model (金价温度计 / 黄金估值):
///  第一层 · 黄金宏观定价环境 (50%):
///   1. 美债10年期实际利率 25%  — lower real yield = hotter (invert).
///   2. 美元指数 15%             — weaker dollar = hotter (invert).
///   3. 金油比 10%               — higher ratio = gold stronger vs oil = hotter.
///  第二层 · 黄金需求与避险环境 (10%):
///   4. 全球央行净购金 2%        — heavier official buying = MORE WORTH BUYING = cooler (invert; quarterly, WGC).
///   5. 全球地缘政治风险 GPR 3%  — higher geopolitical risk = stronger safe-haven demand = cooler (invert).
///   6. 金铜比 5%                — higher ratio = gold stronger vs copper = hotter.
///  第三层 · 黄金市场估值与交易状态 (33%):
///   7. 黄金实际价格历史分位 5%  — higher real price = hotter.
///   8. 金价 ÷ 全球金矿平均 AISC 15% — higher gold / mining cost = more expensive = hotter.
///   9. 黄金 ETF 资金流 5%       — stronger net inflow = hotter.
///  10. CFTC 投机净多头 4%       — more crowded longs = hotter.
///  11. 价格相对长期趋势偏离度 4% — further above trend = hotter.
/// Assigned weights add up to 93%; the remaining 7% is intentionally unassigned
/// (pending the user's next adjustment) and the composite is renormalised over
/// the available assigned weights.
/// Every indicator is ranked inside a rolling 10-year window (or all available data
/// when shorter). Heat score = percentile for “越高越热” indicators and 100 −
/// percentile for “越低越热 / 越高越冷” (inverted) indicators; the composite
/// temperature is the weighted average (renormalised when an indicator is unavailable).
/// </summary>
public static class GoldValuationAnalytics
{
    public const int WindowYears = 10;
    public const int MinDailySamples = 250;
    public const int MinWeeklySamples = 52;
    public const int MinMonthlySamples = 60;
    public const int MinQuarterlySamples = 20;

    public const double RealYieldWeight = 0.25;
    public const double DollarIndexWeight = 0.15;
    public const double GoldOilWeight = 0.10;
    public const double CentralBankWeight = 0.02;
    public const double GeopoliticalRiskWeight = 0.03;
    public const double GoldCopperWeight = 0.05;
    public const double RealGoldPriceWeight = 0.05;
    public const double GoldAiscRatioWeight = 0.15;
    public const double EtfFlowWeight = 0.05;
    public const double CftcWeight = 0.04;
    public const double TrendDeviationWeight = 0.04;

    /// <summary>Sum of the eleven assigned weights (93%); 7% is left unassigned for now.</summary>
    public const double AssignedWeightTotal =
        RealYieldWeight + DollarIndexWeight + GoldOilWeight + CentralBankWeight +
        GeopoliticalRiskWeight + GoldCopperWeight + RealGoldPriceWeight + GoldAiscRatioWeight +
        EtfFlowWeight + CftcWeight + TrendDeviationWeight;

    /// <summary>Weight not yet assigned to any indicator (100% − 93% = 7%).</summary>
    public const double UnassignedWeight = 0.07;

    private const int MaxStaleDailyDays = 14;
    private const int MaxStaleWeeklyDays = 16;
    private const int MaxStaleMonthlyDays = 90;
    private const int MaxStaleQuarterlyDays = 130;
    private const int TrendMinSamples = 600;
    private const int AiscMaxCarryDays = 200;

    private sealed record IndicatorSpec(
        string Key,
        double Weight,
        bool Invert,
        GoldFrequency Frequency,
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
    /// its own trailing 10-year window and weighted with the same fixed weights.
    /// History starts when all eleven indicators have a score.
    /// </summary>
    public static List<ThermometerHistoryPoint> BuildHistory(GoldInputs inputs)
    {
        var specs = BuildSpecs(inputs);
        if (specs.Count == 0 || specs.Any(s => s.Series.Count == 0)) return [];
        var rolling = new Dictionary<string, List<RollingHeat>>(StringComparer.Ordinal);
        var staleDays = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var spec in specs)
        {
            rolling[spec.Key] = BuildRollingHeat(spec.Series, spec.Invert, MinSamplesFor(spec.Frequency));
            staleDays[spec.Key] = MaxStaleFor(spec.Frequency);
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
        var cpi = Normalize(inputs.UsCpi);
        var aisc = Normalize(inputs.Aisc);
        return
        [
            new(GoldIndicatorKeys.RealYield, RealYieldWeight, true, GoldFrequency.Daily,
                Normalize(inputs.RealYield).Where(p => p.Value > -10 && p.Value < 25).ToList()),
            new(GoldIndicatorKeys.DollarIndex, DollarIndexWeight, true, GoldFrequency.Daily,
                Normalize(inputs.DollarIndex).Where(p => p.Value > 0).ToList()),
            new(GoldIndicatorKeys.GoldOilRatio, GoldOilWeight, false, GoldFrequency.Daily,
                BuildRatio(gold, oil)),
            new(GoldIndicatorKeys.CentralBankBuying, CentralBankWeight, true, GoldFrequency.Quarterly,
                Normalize(inputs.CentralBankDemand)),
            new(GoldIndicatorKeys.GeopoliticalRisk, GeopoliticalRiskWeight, true, GoldFrequency.Monthly,
                Normalize(inputs.GeopoliticalRisk).Where(p => p.Value > 0).ToList()),
            new(GoldIndicatorKeys.GoldCopperRatio, GoldCopperWeight, false, GoldFrequency.Daily,
                BuildRatio(gold, copper)),
            new(GoldIndicatorKeys.RealGoldPrice, RealGoldPriceWeight, false, GoldFrequency.Monthly,
                BuildRealGoldPrice(gold, cpi)),
            new(GoldIndicatorKeys.GoldAiscRatio, GoldAiscRatioWeight, false, GoldFrequency.Daily,
                BuildGoldAiscRatio(gold, aisc)),
            new(GoldIndicatorKeys.EtfFlow, EtfFlowWeight, false, GoldFrequency.Monthly,
                Normalize(inputs.EtfFlow)),
            new(GoldIndicatorKeys.CftcNetLong, CftcWeight, false, GoldFrequency.Weekly,
                Normalize(inputs.CftcNetLong)),
            new(GoldIndicatorKeys.TrendDeviation, TrendDeviationWeight, false, GoldFrequency.Daily,
                BuildTrendDeviation(gold)),
        ];
    }

    private static int MinSamplesFor(GoldFrequency frequency) => frequency switch
    {
        GoldFrequency.Daily => MinDailySamples,
        GoldFrequency.Weekly => MinWeeklySamples,
        GoldFrequency.Monthly => MinMonthlySamples,
        _ => MinQuarterlySamples,
    };

    private static int MaxStaleFor(GoldFrequency frequency) => frequency switch
    {
        GoldFrequency.Daily => MaxStaleDailyDays,
        GoldFrequency.Weekly => MaxStaleWeeklyDays,
        GoldFrequency.Monthly => MaxStaleMonthlyDays,
        _ => MaxStaleQuarterlyDays,
    };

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
        if ((asOfDate - latest.Date.Date).TotalDays > MaxStaleFor(spec.Frequency)) return null;
        var windowStart = latest.Date.Date.AddYears(-WindowYears);
        var window = ordered.Where(p => p.Date.Date >= windowStart).Select(p => p.Value).ToList();
        if (window.Count < MinSamplesFor(spec.Frequency)) return null;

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
            spec.Frequency,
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

    /// <summary>
    /// Real gold price = month-end gold close ÷ US CPI × 100 (CPI 2010=100),
    /// dated at the last gold observation of each month.
    /// </summary>
    private static List<GoldIndicatorPoint> BuildRealGoldPrice(
        IReadOnlyList<GoldIndicatorPoint> gold, IReadOnlyList<GoldIndicatorPoint> cpi)
    {
        var result = new List<GoldIndicatorPoint>();
        if (gold.Count == 0 || cpi.Count == 0) return result;
        var cpiByMonth = cpi
            .GroupBy(p => (p.Date.Year, p.Date.Month))
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Date).Last().Value);
        var monthEnds = gold
            .GroupBy(p => (p.Date.Year, p.Date.Month))
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(p => p.Date);
        foreach (var point in monthEnds)
        {
            if (!cpiByMonth.TryGetValue((point.Date.Year, point.Date.Month), out var index) || index <= 0) continue;
            result.Add(new GoldIndicatorPoint(point.Date.Date, point.Value / index * 100.0));
        }
        return result;
    }

    /// <summary>
    /// Gold price ÷ latest published quarterly global mine average AISC (USD/oz). AISC is
    /// carried forward from each quarter-end date to the following gold trading days
    /// (point-in-time: never before its quarter end); gaps longer than 200 days are dropped.
    /// </summary>
    private static List<GoldIndicatorPoint> BuildGoldAiscRatio(
        IReadOnlyList<GoldIndicatorPoint> gold, IReadOnlyList<GoldIndicatorPoint> aisc)
    {
        var result = new List<GoldIndicatorPoint>();
        if (gold.Count == 0 || aisc.Count == 0) return result;
        var index = 0;
        GoldIndicatorPoint? latest = null;
        foreach (var point in gold)
        {
            while (index < aisc.Count && aisc[index].Date.Date <= point.Date.Date)
            {
                latest = aisc[index];
                index++;
            }
            if (latest is null || latest.Value <= 0) continue;
            if ((point.Date.Date - latest.Date.Date).TotalDays > AiscMaxCarryDays) continue;
            result.Add(new GoldIndicatorPoint(point.Date.Date, point.Value / latest.Value));
        }
        return result;
    }

    /// <summary>
    /// Deviation (%) of gold price from its trailing 3-year moving average.
    /// Requires at least ~2.5 years (600 daily points) in the trailing window.
    /// </summary>
    private static List<GoldIndicatorPoint> BuildTrendDeviation(IReadOnlyList<GoldIndicatorPoint> gold)
    {
        var result = new List<GoldIndicatorPoint>();
        if (gold.Count < TrendMinSamples) return result;
        var start = 0;
        var sum = 0.0;
        for (var i = 0; i < gold.Count; i++)
        {
            sum += gold[i].Value;
            var cutoff = gold[i].Date.Date.AddYears(-3);
            while (start < i && gold[start].Date.Date < cutoff)
            {
                sum -= gold[start].Value;
                start++;
            }
            var count = i - start + 1;
            if (count < TrendMinSamples) continue;
            var average = sum / count;
            if (average <= 0) continue;
            result.Add(new GoldIndicatorPoint(gold[i].Date.Date, (gold[i].Value / average - 1.0) * 100.0));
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
