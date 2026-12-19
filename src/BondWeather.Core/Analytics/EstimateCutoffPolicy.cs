namespace BondWeather.Core.Analytics;

/// <summary>
/// Fund NAV is usually struck from the market snapshot around 17:00 Beijing time.
/// The egg estimator therefore follows live data during a weekday before 17:00,
/// freezes after 17:00, and does not refresh on weekends.
/// </summary>
public static class EstimateCutoffPolicy
{
    public static readonly TimeSpan Cutoff = new(17, 0, 0);

    /// <summary>True when the estimate snapshot should be replaced by the live snapshot.</summary>
    public static bool ShouldReplace(
        DateTime beijingNow,
        DateTime liveSourceTime,
        DateTime? storedEstimateSourceTime)
    {
        if (storedEstimateSourceTime is null) return true;
        if (beijingNow.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) return false;

        if (beijingNow.TimeOfDay >= Cutoff)
        {
            // Before the cutoff the estimate belongs to the current trading day and
            // is frozen once 17:00 passes. If no estimate exists for today yet (for
            // example the app was first opened at 18:00), accept one closing snapshot.
            // On a holiday the feed may keep returning the same older session, so
            // only accept a snapshot that actually carries newer trade data.
            return storedEstimateSourceTime.Value.Date != beijingNow.Date &&
                   liveSourceTime > storedEstimateSourceTime.Value;
        }

        // Weekday before 17:00: only a snapshot from today can be live for today's NAV.
        // A holiday / stale feed leaves the previous trading day's estimate in place.
        return liveSourceTime.Date == beijingNow.Date;
    }

    public static string StatusText(
        DateTime beijingNow,
        DateTime? storedEstimateSourceTime,
        DateTime? liveSourceTime = null)
    {
        if (storedEstimateSourceTime is null) return "等待估算快照";
        if (beijingNow.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return "休息日不更新";
        if (beijingNow.TimeOfDay >= Cutoff)
            return storedEstimateSourceTime.Value.Date == beijingNow.Date
                ? "已按 17:00 口径冻结"
                : "盘后沿用上一交易日";
        if (storedEstimateSourceTime.Value.Date == beijingNow.Date)
            return "实时更新 · 17:00 截止";
        return "等待今日行情 · 沿用上一交易日";
    }

    public static bool IsRestDay(DateTime beijingNow) =>
        beijingNow.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
}
