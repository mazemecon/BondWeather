namespace BondWeather.Core.Models;

/// <summary>
/// The six growth indices of the 成长 section (framework stage, display order).
/// The growth section mirrors the 红利 page and reuses the proven quote / history /
/// valuation plumbing:
///   - CSI-published indices (科创50, 科创创业50, 沪深300成长, 中证1000) come from the
///     official CSI index-perf endpoint (csindex.com.cn);
///   - Shenzhen indices (创业板指, 创业板50) come from Tencent's public kline endpoint;
///   - intraday quotes come from Xueqiu for all six;
///   - PE / PB / dividend yield come from the 易方达指数直通车 public files (all six
///     codes are covered).
/// The catalog is provisional and can be swapped or extended freely.
/// </summary>
public static class GrowthIndexCatalog
{
    public static readonly IReadOnlyList<DividendIndexInfo> All =
    [
        new("399006", "创业板指", "创业板指数", "399006", "深市", "CNY",
            "深圳证券信息 · 经腾讯行情", DividendIndexProvider.Tencent, "sz399006",
            DividendQuoteProvider.Xueqiu, "SZ399006") { EfIndexCode = "399006" },
        new("000688", "科创50", "上证科创板50成份指数", "000688", "A股", "CNY",
            "中证指数有限公司", DividendIndexProvider.CsIndex, "000688",
            DividendQuoteProvider.Xueqiu, "SH000688") { EfIndexCode = "000688" },
        new("399673", "创业板50", "创业板50指数", "399673", "深市", "CNY",
            "深圳证券信息 · 经腾讯行情", DividendIndexProvider.Tencent, "sz399673",
            DividendQuoteProvider.Xueqiu, "SZ399673") { EfIndexCode = "399673" },
        new("931643", "科创创业50", "中证科创创业50指数", "931643", "A股", "CNY",
            "中证指数有限公司", DividendIndexProvider.CsIndex, "931643",
            DividendQuoteProvider.Xueqiu, "CSI931643") { EfIndexCode = "931643" },
        new("000918", "沪深300成长", "沪深300成长指数", "000918", "A股", "CNY",
            "中证指数有限公司", DividendIndexProvider.CsIndex, "000918",
            DividendQuoteProvider.Xueqiu, "SH000918") { EfIndexCode = "000918" },
        new("000852", "中证1000", "中证1000指数", "000852", "A股", "CNY",
            "中证指数有限公司", DividendIndexProvider.CsIndex, "000852",
            DividendQuoteProvider.Xueqiu, "SH000852") { EfIndexCode = "000852" },
    ];

    public static DividendIndexInfo Get(string id) =>
        All.FirstOrDefault(x => x.Id == id) ?? throw new ArgumentException($"未知的成长指数：{id}", nameof(id));
}
