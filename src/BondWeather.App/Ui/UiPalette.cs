using System.Globalization;
using System.Windows.Media;

namespace BondWeather.App.Ui;

public static class UiPalette
{
    public static readonly Brush Ink = Freeze("#132D38");
    public static readonly Brush InkSoft = Freeze("#2C4650");
    public static readonly Brush Muted = Freeze("#6B7D7D");
    public static readonly Brush Subtle = Freeze("#93A2A0");
    public static readonly Brush Accent = Freeze("#187A73");
    public static readonly Brush AccentDark = Freeze("#0E5B56");
    public static readonly Brush AccentSoft = Freeze("#E5F2EE");
    public static readonly Brush Gold = Freeze("#E2AE56");
    public static readonly Brush GoldSoft = Freeze("#FFF4D9");
    public static readonly Brush Up = Freeze("#D85D4C");
    public static readonly Brush UpSoft = Freeze("#FCEBE7");
    public static readonly Brush Down = Freeze("#25896E");
    public static readonly Brush DownSoft = Freeze("#E6F4EE");
    public static readonly Brush Flat = Freeze("#95A5A1");
    public static readonly Brush FlatSoft = Freeze("#F0F3F1");
    public static readonly Brush Page = Freeze("#F3F5F1");
    public static readonly Brush Surface = Freeze("#FFFFFF");
    public static readonly Brush Line = Freeze("#E6ECE8");
    public static readonly Brush Warning = Freeze("#A76A16");
    public static readonly Brush WarningSoft = Freeze("#FFF5E2");
    public static readonly Brush Danger = Freeze("#B54736");
    public static readonly Brush DangerSoft = Freeze("#FDEDE9");
    public static readonly Brush Navy = Freeze("#102A35");
    public static readonly Brush NavyLight = Freeze("#1B3A46");

    public static SolidColorBrush Freeze(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    public static SolidColorBrush WithAlpha(Brush source, byte alpha)
    {
        var color = source is SolidColorBrush solid ? solid.Color : Colors.Transparent;
        var brush = new SolidColorBrush(Color.FromArgb(alpha, color.R, color.G, color.B));
        brush.Freeze();
        return brush;
    }

    public static Brush ReturnBrush(double? value)
    {
        if (value is null) return Muted;
        if (value.Value > 1e-9) return Up;
        if (value.Value < -1e-9) return Down;
        return Muted;
    }
}

public static class UiFormat
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Signed(double? value, int decimals, string suffix = "")
    {
        if (value is null) return "--";
        var v = value.Value;
        if (Math.Abs(v) < Math.Pow(10, -decimals) / 2) return (0).ToString("F" + decimals, Inv) + suffix;
        return (v > 0 ? "+" : "") + v.ToString("F" + decimals, Inv) + suffix;
    }

    public static string SignedPct(double? value, int decimals = 2) =>
        value is null ? "--" : Signed(value, decimals, "%");

    public static string Yield(double? value) => value is null ? "--" : value.Value.ToString("F4", Inv) + "%";

    public static string Bp(double? value)
    {
        if (value is null) return "--";
        return Signed(value, 2, "BP");
    }

    public static string Eggs(double? value)
    {
        if (value is null) return "--";
        var text = Signed(value, 1);
        return text.EndsWith(".0", StringComparison.Ordinal)
            ? text + " 蛋"
            : text + " 蛋";
    }

    public static string Time(DateTime? value) =>
        value is null ? "--" : value.Value.ToString("HH:mm:ss", Inv);

    public static string DateTimeText(DateTime? value) =>
        value is null ? "--" : value.Value.ToString("yyyy-MM-dd HH:mm:ss", Inv);

    public static string Date(DateTime? value) =>
        value is null ? "--" : value.Value.ToString("yyyy-MM-dd", Inv);

    public static string ShortDate(DateTime? value) =>
        value is null ? "--" : value.Value.ToString("MM-dd", Inv);

    public static string PercentShare(double value, int decimals = 0) =>
        (value * 100).ToString("F" + decimals, Inv) + "%";

    /// <summary>
    /// Display a quote timestamp inside the bond-market session (09:00–17:00,
    /// 24-hour clock), moving weekend dates back to the latest weekday. This is
    /// a presentation clock for the NAV-estimate section, never a new estimate.
    /// </summary>
    public static DateTime SessionQuoteTime(DateTime source)
    {
        var date = source.Date;
        while (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            date = date.AddDays(-1);
        var time = source.TimeOfDay;
        if (time < new TimeSpan(9, 0, 0)) time = new TimeSpan(9, 0, 0);
        if (time > new TimeSpan(17, 0, 0)) time = new TimeSpan(17, 0, 0);
        return DateTime.SpecifyKind(date + time, DateTimeKind.Unspecified);
    }

    public static string RealtimeQuote(DateTime source) =>
        "实时行情：" + SessionQuoteTime(source).ToString("yyyy-MM-dd HH:mm", Inv);
}
