namespace BondWeather.Core.Models;

/// <summary>
/// The five growth indices of the 成长 section (v1.26.0, display order):
/// 沪深300 (000300), 中证A500 (000510), 创业板指 (399006), 科创50 (000688),
/// 恒生科技 (HSTECH). The growth section mirrors the 红利 page and reuses the
/// proven quote / history / valuation plumbing:
///   - CSI-published indices (沪深300, 中证A500, 科创50) come from the official
///     CSI index-perf endpoint (csindex.com.cn);
///   - 创业板指 (sz399006) and 恒生科技 (hkHSTECH) come from Tencent's public kline
///     endpoint (the CSI endpoint does not cover Shenzhen indices and does not serve
///     the Hang Seng Tech Index);
///   - intraday quotes come from Xueqiu for all five (SH000300, SH000510, SZ399006,
///     SH000688, HKHSTECH); 恒生科技 trades until 16:00 Beijing time;
///   - PE / PB / dividend yield come from the 易方达指数直通车 public files
///     (000300, 000510, 399006, 000688 and HSTECH are all covered).
/// </summary>
public static class GrowthIndexCatalog
{
    public static readonly IReadOnlyList<DividendIndexInfo> All =
    [
        new("000300", "沪深300", "沪深300指数", "000300", "A股", "CNY",
            "中证指数有限公司", DividendIndexProvider.CsIndex, "000300",
            DividendQuoteProvider.Xueqiu, "SH000300") { EfIndexCode = "000300" },
        new("000510", "中证A500", "中证A500指数", "000510", "A股", "CNY",
            "中证指数有限公司", DividendIndexProvider.CsIndex, "000510",
            DividendQuoteProvider.Xueqiu, "SH000510") { EfIndexCode = "000510" },
        new("399006", "创业板指", "创业板指数", "399006", "深市", "CNY",
            "深圳证券信息 · 经腾讯行情", DividendIndexProvider.Tencent, "sz399006",
            DividendQuoteProvider.Xueqiu, "SZ399006") { EfIndexCode = "399006" },
        new("000688", "科创50", "上证科创板50成份指数", "000688", "A股", "CNY",
            "中证指数有限公司", DividendIndexProvider.CsIndex, "000688",
            DividendQuoteProvider.Xueqiu, "SH000688") { EfIndexCode = "000688" },
        new("HSTECH", "恒生科技", "恒生科技指数", "HSTECH", "港股", "HKD",
            "恒生指数公司 · 经腾讯行情", DividendIndexProvider.Tencent, "hkHSTECH",
            DividendQuoteProvider.Xueqiu, "HKHSTECH")
        {
            CloseTime = new TimeSpan(16, 0, 0),
            EfIndexCode = "HSTECH",
        },
    ];

    public static DividendIndexInfo Get(string id) =>
        All.FirstOrDefault(x => x.Id == id) ?? throw new ArgumentException($"未知的成长指数：{id}", nameof(id));
}
