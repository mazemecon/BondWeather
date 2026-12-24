namespace BondWeather.Core.Models;

/// <summary>
/// The four growth indices of the 成长 section (v1.27.0, display order):
/// 中证A500 (000510), 创业板指 (399006), 科创50 (000688), 恒生互联网 (HSIII).
/// The growth section mirrors the 红利 page and reuses the proven quote / history /
/// valuation plumbing:
///   - CSI-published indices (中证A500, 科创50) come from the official CSI
///     index-perf endpoint (csindex.com.cn);
///   - 创业板指 (sz399006) comes from Tencent's public kline endpoint;
///   - 恒生互联网科技业指数 (HKHSIII, 恒生指数公司) daily history comes from Xueqiu's
///     public kline endpoint (the CSI and Tencent kline endpoints do not serve it),
///     1,000 bars per page back to its 2018-05-11 start;
///   - intraday quotes come from Xueqiu for all four (SH000510, SZ399006, SH000688,
///     HKHSIII); 恒生互联网 trades until 16:00 Beijing time;
///   - PE / PB / dividend yield come from the 易方达指数直通车 public files
///     (000510, 399006, 000688 and HSIII are all covered).
/// </summary>
public static class GrowthIndexCatalog
{
    public static readonly IReadOnlyList<DividendIndexInfo> All =
    [
        new("000510", "中证A500", "中证A500指数", "000510", "A股", "CNY",
            "中证指数有限公司", DividendIndexProvider.CsIndex, "000510",
            DividendQuoteProvider.Xueqiu, "SH000510") { EfIndexCode = "000510" },
        new("399006", "创业板指", "创业板指数", "399006", "深市", "CNY",
            "深圳证券信息 · 经腾讯行情", DividendIndexProvider.Tencent, "sz399006",
            DividendQuoteProvider.Xueqiu, "SZ399006") { EfIndexCode = "399006" },
        new("000688", "科创50", "上证科创板50成份指数", "000688", "A股", "CNY",
            "中证指数有限公司", DividendIndexProvider.CsIndex, "000688",
            DividendQuoteProvider.Xueqiu, "SH000688") { EfIndexCode = "000688" },
        new("HSIII", "恒生互联网", "恒生互联网科技业指数", "HSIII", "港股", "HKD",
            "恒生指数公司 · 经雪球行情", DividendIndexProvider.Xueqiu, "HKHSIII",
            DividendQuoteProvider.Xueqiu, "HKHSIII")
        {
            CloseTime = new TimeSpan(16, 0, 0),
            EfIndexCode = "HSIII",
        },
    ];

    public static DividendIndexInfo Get(string id) =>
        All.FirstOrDefault(x => x.Id == id) ?? throw new ArgumentException($"未知的成长指数：{id}", nameof(id));

    /// <summary>
    /// Benchmark for the 成长比值 indicator: 中证红利指数 (000922). Daily closes come
    /// from Tencent's public kline endpoint (sh000922, 7-year chunks back to 2012); the
    /// CSI endpoint blocks the full-range 2012-2026 request with a 403 WAF page.
    /// The growth ratio is benchmark close / growth-index close (higher = growth relatively cheap).
    /// </summary>
    public static readonly DividendIndexInfo DividendBenchmark = new(
        "000922", "中证红利", "中证红利指数", "000922", "A股", "CNY",
        "中证指数有限公司 · 经腾讯行情", DividendIndexProvider.Tencent, "sh000922");
}

/// <summary>
/// One quarterly report point of the 易方达指数直通车 financial-indicator file
/// (index_financial_indicator_{code}.json): ROE (%) and net-profit YoY growth (%).
/// </summary>
public sealed record GrowthFinancialPoint(DateTime Date, double? Roe, double? NetProfitYoy);

/// <summary>
/// Financial-indicator series of one index parsed from the 易方达指数直通车 file:
/// quarterly ROE and quarterly net-profit YoY growth, ascending by report date.
/// The file is published for A-share CSI indices only; Hang Seng indices such as
/// 恒生互联网 have no file (404), leaving both series empty.
/// </summary>
public sealed record GrowthFinancialSeries(
    IReadOnlyList<DividendMetricPoint> RoeSeries,
    IReadOnlyList<DividendMetricPoint> NetProfitGrowthSeries)
{
    public static readonly GrowthFinancialSeries Empty = new([], []);
    public bool HasAny => RoeSeries.Count > 0 || NetProfitGrowthSeries.Count > 0;
}
