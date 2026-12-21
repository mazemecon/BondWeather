using BondWeather.Core.Models;

namespace BondWeather.Core.Analytics;

/// <summary>One normalized daily bar of a dividend index.</summary>
public sealed record DividendBar(DateTime Date, double Close, double? DailyPct, double? CumulativePct);

/// <summary>Range statistics for one dividend index over a selected look-back window.</summary>
public sealed record DividendRangeSummary(
    IReadOnlyList<DividendBar> Bars,
    int TradingDays,
    double? PeriodReturnPct,
    double? LatestDailyPct,
    double? PeriodHigh,
    double? PeriodLow,
    int UpDays,
    int DownDays)
{
    public bool HasData => Bars.Count > 0;

    public static DividendRangeSummary Empty { get; } = new([], 0, null, null, null, null, 0, 0);
}

/// <summary>
/// Daily-return and range helpers for the dividend index cards. Price-index
/// closes only (dividends excluded), consistent with the published index levels.
/// </summary>
public static class DividendAnalytics
{
    public const string DefaultRangeKey = "1y";
    public const string IntradayRangeKey = "intraday";

    // A-share and Hong Kong index sessions both open at 09:30 Beijing time. Before
    // that, Xueqiu stamps today's date on yesterday's close, which must not be drawn
    // as a new bar.
    private static readonly TimeSpan SessionStart = new(9, 30, 0);

    /// <summary>Default market close (A-share session ends at 15:00 Beijing time).</summary>
    public static readonly TimeSpan DefaultCloseTime = new(15, 0, 0);

    /// <summary>
    /// After the close the 60-second loop keeps polling for this short settle window
    /// so the final closing print is picked up, then stops until the next session.
    /// </summary>
    public static readonly TimeSpan CloseSettle = TimeSpan.FromMinutes(2);

    /// <summary>
    /// True when the quote is today's live quote: the market is still trading
    /// (09:30 ≤ now &lt; close) and the quote was stamped at or after the open.
    /// After the close it is no longer "live" — it is the closing quote.
    /// </summary>
    public static bool IsLiveQuote(DividendQuote? quote, DateTime nowBeijing, TimeSpan? closeTime = null)
    {
        var close = closeTime ?? DefaultCloseTime;
        return quote is not null
            && quote.QuoteDate == nowBeijing.Date
            && nowBeijing.TimeOfDay >= SessionStart
            && nowBeijing.TimeOfDay < close
            && quote.QuoteTime.TimeOfDay >= SessionStart;
    }

    /// <summary>
    /// True when the market has closed today (now ≥ close) and the quote is today's
    /// quote: it carries the closing level, even though the source keeps stamping a
    /// later time on it.
    /// </summary>
    public static bool IsCloseQuote(DividendQuote? quote, DateTime nowBeijing, TimeSpan? closeTime = null)
    {
        var close = closeTime ?? DefaultCloseTime;
        return quote is not null
            && quote.QuoteDate == nowBeijing.Date
            && nowBeijing.TimeOfDay >= close
            && quote.QuoteTime.TimeOfDay >= SessionStart;
    }

    /// <summary>True for today's live or closing quote (a quote that represents today's session).</summary>
    public static bool IsSessionQuote(DividendQuote? quote, DateTime nowBeijing, TimeSpan? closeTime = null) =>
        IsLiveQuote(quote, nowBeijing, closeTime) || IsCloseQuote(quote, nowBeijing, closeTime);

    /// <summary>
    /// Display time of a quote. The sources keep refreshing the timestamp after the
    /// close while the value stays at the closing level, so a post-close stamp is
    /// clamped to the market close (15:00 for A-shares, 16:00 for the Hang Seng index).
    /// </summary>
    public static DateTime QuoteStamp(DividendQuote quote, TimeSpan? closeTime = null)
    {
        var close = closeTime ?? DefaultCloseTime;
        return quote.QuoteTime.TimeOfDay > close ? quote.QuoteDate + close : quote.QuoteTime;
    }

    /// <summary>
    /// True while the 60-second loop should keep polling this index's quote: during
    /// the session plus the short settle window after the close. Outside that window
    /// updates stop and the card stays frozen on the closing level.
    /// </summary>
    public static bool IsQuoteRefreshDue(DividendIndexInfo info, DateTime nowBeijing)
    {
        if (info.QuoteProvider == DividendQuoteProvider.None) return false;
        var t = nowBeijing.TimeOfDay;
        return t >= SessionStart && t < info.CloseTime + CloseSettle;
    }

    /// <summary>
    /// Overlay the real-time quote onto daily closes: replace the last bar when the
    /// quote is for the same date, or append today's bar when the published daily
    /// series has not caught up yet. Pre-open quotes and stale quotes are ignored.
    /// </summary>
    public static IReadOnlyList<DividendIndexPoint> MergeLiveQuote(
        IReadOnlyList<DividendIndexPoint> points, DividendQuote? quote, DateTime nowBeijing)
    {
        if (quote is null || points.Count == 0) return points;
        if (quote.Current <= 0 || double.IsNaN(quote.Current) || double.IsInfinity(quote.Current)) return points;
        var lastDate = points[^1].Date.Date;
        var quoteDate = quote.QuoteDate;
        if (quoteDate < lastDate) return points;
        if (quoteDate == nowBeijing.Date && quote.QuoteTime.TimeOfDay < SessionStart) return points;
        var merged = new List<DividendIndexPoint>(points.Count + 1);
        merged.AddRange(points);
        if (quoteDate == lastDate)
            merged[^1] = new DividendIndexPoint(lastDate, quote.Current);
        else
            merged.Add(new DividendIndexPoint(quoteDate, quote.Current));
        return merged;
    }

    /// <summary>Normalize raw closes and compute daily and since-first cumulative returns (percent).</summary>
    public static IReadOnlyList<DividendBar> BuildDailySeries(IReadOnlyList<DividendIndexPoint> points)
    {
        var normalized = Normalize(points);
        if (normalized.Count == 0) return [];
        var output = new List<DividendBar>(normalized.Count);
        var first = normalized[0].Close;
        for (var i = 0; i < normalized.Count; i++)
        {
            double? daily = null;
            if (i > 0 && normalized[i - 1].Close > 0)
                daily = (normalized[i].Close / normalized[i - 1].Close - 1) * 100;
            double? cumulative = first > 0 ? (normalized[i].Close / first - 1) * 100 : null;
            output.Add(new DividendBar(normalized[i].Date, normalized[i].Close, daily, cumulative));
        }
        return output;
    }

    /// <summary>Start date for a range key measured back from the latest data date; null means all history.</summary>
    public static DateTime? StartDateFor(DateTime lastDate, string rangeKey)
    {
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
        return months is null ? null : lastDate.Date.AddMonths(-months.Value);
    }

    /// <summary>
    /// Summarize the visible window for one index. Daily returns stay anchored to
    /// the full series (the first visible day still shows its move versus the prior
    /// close); cumulative returns and the period return are rebased to the first
    /// visible close.
    /// </summary>
    public static DividendRangeSummary Summarize(IReadOnlyList<DividendIndexPoint> points, string rangeKey)
    {
        var daily = BuildDailySeries(points);
        if (daily.Count == 0) return DividendRangeSummary.Empty;
        var start = StartDateFor(daily[^1].Date, rangeKey) ?? daily[0].Date;
        var visible = daily.Where(x => x.Date >= start).ToList();
        if (visible.Count == 0) visible = daily.ToList();
        var first = visible[0].Close;
        var bars = visible
            .Select(x => x with { CumulativePct = first > 0 ? (x.Close / first - 1) * 100 : null })
            .ToList();
        double? periodReturn = bars.Count > 1 ? (bars[^1].Close / first - 1) * 100 : null;
        var validDays = bars.Where(x => x.DailyPct is not null).ToList();
        var upDays = validDays.Count(x => x.DailyPct > 0);
        var downDays = validDays.Count(x => x.DailyPct < 0);
        return new DividendRangeSummary(
            bars,
            bars.Count,
            periodReturn,
            bars[^1].DailyPct,
            bars.Max(x => x.Close),
            bars.Min(x => x.Close),
            upDays,
            downDays);
    }

    /// <summary>
    /// Shortest calendar span (days) for which an annualised return is shown.
    /// Windows shorter than this (e.g. an intraday session) are not annualised.
    /// </summary>
    public const int MinAnnualizeDays = 25;

    /// <summary>
    /// Calendar-day annualised return (CAGR) between the first and last visible
    /// close: (last / first)^(365.25 / days) − 1, in percent. Returns null when
    /// the closes are invalid or the span is shorter than <see cref="MinAnnualizeDays"/>.
    /// </summary>
    public static double? AnnualizedReturnPct(DateTime firstDate, double firstClose, DateTime lastDate, double lastClose)
    {
        if (firstClose <= 0 || lastClose <= 0) return null;
        if (double.IsNaN(firstClose) || double.IsNaN(lastClose)
            || double.IsInfinity(firstClose) || double.IsInfinity(lastClose)) return null;
        var days = (lastDate.Date - firstDate.Date).TotalDays;
        if (days < MinAnnualizeDays) return null;
        var annualized = Math.Pow(lastClose / firstClose, 365.25 / days) - 1;
        if (double.IsNaN(annualized) || double.IsInfinity(annualized)) return null;
        return annualized * 100;
    }

    /// <summary>Keep valid closes only, de-duplicated by date and sorted ascending.</summary>
    public static IReadOnlyList<DividendIndexPoint> Normalize(IReadOnlyList<DividendIndexPoint> points)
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
