using BondWeather.Core.Models;

namespace BondWeather.Core.Analytics;

public static class IndexAnalytics
{
    /// <summary>Build the per-day table, including the first day's return against the prior close (if available).</summary>
    public static IReadOnlyList<DailyReturn> BuildDailySeries(IndexSeries series)
    {
        var points = Normalize(series.Points);
        if (points.Count == 0) return [];
        var output = new List<DailyReturn>(points.Count);
        var first = points[0].Close;
        for (var i = 0; i < points.Count; i++)
        {
            double? daily = null;
            if (i > 0 && points[i - 1].Close > 0)
                daily = (points[i].Close / points[i - 1].Close - 1) * 100;
            double? eggs = daily is null ? null : daily.Value / 0.01;
            double? cumulative = first > 0 ? (points[i].Close / first - 1) * 100 : null;
            output.Add(new DailyReturn(points[i].Date, points[i].Close, daily, eggs, cumulative));
        }
        return output;
    }

    public static IReadOnlyList<DailyReturn> SliceDaily(
        IReadOnlyList<DailyReturn> allDaily,
        DateTime startDate)
    {
        if (allDaily.Count == 0) return [];
        var startIndex = 0;
        while (startIndex < allDaily.Count && allDaily[startIndex].Date < startDate.Date) startIndex++;
        if (startIndex >= allDaily.Count) return [];
        var baseClose = allDaily[startIndex].Close;
        var result = new List<DailyReturn>(allDaily.Count - startIndex);
        for (var i = startIndex; i < allDaily.Count; i++)
        {
            var x = allDaily[i];
            var cumulative = baseClose > 0 ? (x.Close / baseClose - 1) * 100 : (double?)null;
            result.Add(x with { CumulativeReturnPct = cumulative });
        }
        return result;
    }

    public static DateTime? StartDateFor(IndexSeries series, string rangeKey)
    {
        if (series.Points.Count == 0) return null;
        var last = series.LastDate.Date;
        int? months = rangeKey switch
        {
            "1m" => 1,
            "3m" => 3,
            "6m" => 6,
            "1y" => 12,
            "3y" => 36,
            "5y" => 60,
            "10y" => 120,
            _ => null,
        };
        if (months is null) return series.FirstDate.Date;
        return last.AddMonths(-months.Value);
    }

    public static DrawdownReport AnalyzeDrawdown(IReadOnlyList<IndexPoint> points, double thresholdPct)
    {
        if (double.IsNaN(thresholdPct) || thresholdPct <= 0)
            throw new ArgumentOutOfRangeException(nameof(thresholdPct), "回撤阈值必须大于 0。");

        var normalized = Normalize(points);
        if (normalized.Count == 0)
            return new DrawdownReport(thresholdPct, [], [], 0, default, null, 0);

        var drawdownPoints = new List<DrawdownPoint>(normalized.Count);
        var drawdowns = new double[normalized.Count];
        var episodes = new List<DrawdownEpisode>();
        var peakValue = normalized[0].Close;
        var peakIndex = 0;
        var troughValue = normalized[0].Close;
        var troughIndex = 0;
        var firstBelow = -1;
        var lastBelow = -1;
        var maxUnderwater = 0;
        var lastPeakDate = normalized[0].Date;

        for (var i = 0; i < normalized.Count; i++)
        {
            var close = normalized[i].Close;
            if (i == 0 || close >= peakValue)
            {
                if (i > 0 && troughValue < peakValue)
                {
                    maxUnderwater = Math.Max(maxUnderwater, i - peakIndex);
                    if (firstBelow >= 0 && lastBelow >= firstBelow)
                    {
                        var depth = (peakValue - troughValue) / peakValue * 100;
                        if (depth + 1e-9 >= thresholdPct)
                        {
                            episodes.Add(new DrawdownEpisode(
                                episodes.Count + 1,
                                normalized[peakIndex].Date,
                                normalized[firstBelow].Date,
                                normalized[lastBelow].Date,
                                normalized[troughIndex].Date,
                                normalized[i].Date,
                                depth,
                                troughIndex - peakIndex,
                                i - peakIndex,
                                lastBelow - firstBelow + 1,
                                false));
                        }
                    }
                }
                peakValue = close;
                peakIndex = i;
                troughValue = close;
                troughIndex = i;
                firstBelow = -1;
                lastBelow = -1;
                lastPeakDate = normalized[i].Date;
            }
            else
            {
                if (close < troughValue)
                {
                    troughValue = close;
                    troughIndex = i;
                }
            }

            var drawdown = close / peakValue - 1;
            drawdowns[i] = drawdown;
            drawdownPoints.Add(new DrawdownPoint(normalized[i].Date, close, peakValue, drawdown * 100));
            if (i > 0 && drawdown * 100 <= -thresholdPct + 1e-9)
            {
                if (firstBelow < 0) firstBelow = i;
                lastBelow = i;
            }
        }

        // Final, still-underwater episode.
        if (troughValue < peakValue)
        {
            maxUnderwater = Math.Max(maxUnderwater, normalized.Count - 1 - peakIndex);
            if (firstBelow >= 0 && lastBelow >= firstBelow)
            {
                var depth = (peakValue - troughValue) / peakValue * 100;
                if (depth + 1e-9 >= thresholdPct)
                {
                    episodes.Add(new DrawdownEpisode(
                        episodes.Count + 1,
                        normalized[peakIndex].Date,
                        normalized[firstBelow].Date,
                        normalized[lastBelow].Date,
                        normalized[troughIndex].Date,
                        null,
                        depth,
                        troughIndex - peakIndex,
                        normalized.Count - 1 - peakIndex,
                        lastBelow - firstBelow + 1,
                        true));
                }
            }
        }

        var deepest = episodes.OrderByDescending(x => x.MaxDrawdownPct).ThenBy(x => x.PeakDate).FirstOrDefault();
        return new DrawdownReport(
            thresholdPct,
            drawdownPoints,
            episodes,
            drawdownPoints[^1].DrawdownPct,
            lastPeakDate,
            deepest,
            maxUnderwater);
    }

    public static IReadOnlyList<IndexPoint> Normalize(IReadOnlyList<IndexPoint> points)
    {
        if (points.Count == 0) return [];
        return points
            .Where(x => x.Close > 0 && !double.IsNaN(x.Close) && !double.IsInfinity(x.Close))
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }
}
