namespace BondWeather.Core;

public static class BeijingClock
{
    private static readonly TimeZoneInfo Zone =
        TimeZoneInfo.FindSystemTimeZoneById("China Standard Time");

    public static DateTime Now => DateTime.SpecifyKind(
        TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Zone).DateTime, DateTimeKind.Unspecified);

    public static DateTime FromUnixMilliseconds(long milliseconds) =>
        DateTime.SpecifyKind(
            TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds(milliseconds), Zone).DateTime,
            DateTimeKind.Unspecified);

    public static string SessionLabel(DateTime now)
    {
        if (now.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) return "周末休市";
        var minutes = now.Hour * 60 + now.Minute;
        if (minutes is >= 9 * 60 and <= 12 * 60) return "交易时段";
        if (minutes is > 12 * 60 and < 13 * 60) return "午间休市";
        if (minutes is >= 13 * 60 and < 17 * 60) return "交易时段";
        if (minutes is >= 17 * 60 and < 20 * 60) return "盘后 · 今日行情";
        if (minutes is >= 20 * 60) return "已收盘";
        return "未开盘";
    }
}
