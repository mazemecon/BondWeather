namespace BondWeather.Core.Models;

/// <summary>Upstream data source for a dividend index's daily close series.</summary>
public enum DividendIndexProvider
{
    /// <summary>China Securities Index Co. official index-perf endpoint (csindex.com.cn).</summary>
    CsIndex,
    /// <summary>CNBC market-data chart endpoint, used for S&amp;P DJI and Hang Seng indices.</summary>
    Cnbc,
    /// <summary>Tencent public kline endpoint (web.ifzq.gtimg.cn), used for Shenzhen indices such as 创业板指 (sz399006).</summary>
    Tencent,
    /// <summary>Xueqiu public chart kline endpoint (stock.xueqiu.com), used for Hang Seng indices such as 恒生互联网科技业指数 (HKHSIII).</summary>
    Xueqiu,
}

/// <summary>Upstream source for an index's intraday real-time quote.</summary>
public enum DividendQuoteProvider
{
    /// <summary>No intraday quote source.</summary>
    None,
    /// <summary>Xueqiu public quote endpoint (covers the CSI custom codes and Hang Seng HSSCSOY).</summary>
    Xueqiu,
    /// <summary>CNBC quote service (covers S&amp;P DJI SPCLLHCP, which Xueqiu does not carry).</summary>
    CnbcQuote,
}

/// <summary>Static definition of one dividend strategy index shown on the dividend page.</summary>
public sealed record DividendIndexInfo(
    string Id,
    string Name,
    string FullName,
    string Code,
    string Market,
    string Currency,
    string Source,
    DividendIndexProvider Provider,
    string ProviderSymbol,
    DividendQuoteProvider QuoteProvider = DividendQuoteProvider.None,
    string QuoteSymbol = "")
{
    /// <summary>
    /// Beijing-time market close of the index. A-share indices (including the S&amp;P
    /// China A-share dividend index) close at 15:00; the Hang Seng Stock Connect
    /// index trades on HKEX until 16:00. Real-time quotes stop at this time and the
    /// card freezes on the closing level.
    /// </summary>
    public TimeSpan CloseTime { get; init; } = new(15, 0, 0);

    /// <summary>
    /// FundDB (韭圈儿) index-valuation code, e.g. "h30269.CSI". Kept for the legacy
    /// FundDB client and references; valuation data now comes from 易方达指数直通车
    /// (<see cref="EfIndexCode"/>) and 数息路 (<see cref="XushiluCode"/>).
    /// </summary>
    public string FundDbCode { get; init; } = "";

    /// <summary>
    /// 易方达指数直通车 (www.etf.com.cn) index code used in its public CDN files:
    /// h30269, 931446, 930955, 932422 and HSSCSOY. Empty for SPCLLHCP (not covered).
    /// </summary>
    public string EfIndexCode { get; init; } = "";

    /// <summary>
    /// 数息路 (xushilu.com) valuation code, "SPCLLHCP", used for the S&amp;P dividend
    /// low-volatility 50 index only. Empty for the other five indices.
    /// </summary>
    public string XushiluCode { get; init; } = "";
}

/// <summary>One daily close of a dividend index (price index, dividends excluded).</summary>
public sealed record DividendIndexPoint(DateTime Date, double Close);

/// <summary>Cached daily close series for one dividend index.</summary>
public sealed record DividendIndexSeries
{
    public required string IndexId { get; init; }
    public required string DisplayName { get; init; }
    public required string Code { get; init; }
    public string Source { get; init; } = "";
    public required IReadOnlyList<DividendIndexPoint> Points { get; init; }
    public DateTime FetchedAt { get; init; }
    public bool IsFromCache { get; init; }
    public DateTime FirstDate => Points.Count == 0 ? default : Points[0].Date;
    public DateTime LastDate => Points.Count == 0 ? default : Points[^1].Date;
}

/// <summary>
/// One intraday real-time quote. <see cref="QuoteTime"/> is Beijing wall-clock
/// time so it can be compared directly with the daily bars and BeijingClock.
/// </summary>
public sealed record DividendQuote(
    string IndexId,
    double Current,
    double PrevClose,
    double ChangePct,
    DateTime QuoteTime,
    string Source)
{
    public DateTime QuoteDate => QuoteTime.Date;
}

/// <summary>One intraday minute point; time-of-day is meaningful.</summary>
public sealed record DividendIntradayPoint(DateTime Time, double Value);

/// <summary>Today's (or the latest session's) minute series plus the previous close.</summary>
public sealed record DividendIntradaySeries(
    string IndexId,
    double PrevClose,
    IReadOnlyList<DividendIntradayPoint> Points)
{
    public DateTime TradingDate => Points.Count == 0 ? default : Points[^1].Time.Date;
}

/// <summary>
/// The six dividend low-volatility indices of the 红利 section, in display order.
/// CSI codes are served by the official CSI index-perf endpoint; SPCLLHCP and
/// HSSCSOY are served by the CNBC chart endpoint (S&amp;P DJI and Hang Seng do not
/// offer a public history API that this desktop tool can call directly).
/// Intraday quotes come from Xueqiu for five indices and from CNBC for SPCLLHCP.
/// </summary>
public static class DividendIndexCatalog
{
    public static readonly IReadOnlyList<DividendIndexInfo> All =
    [
        new("h30269", "中证红利低波", "中证红利低波动指数", "H30269", "A股", "CNY",
            "中证指数有限公司", DividendIndexProvider.CsIndex, "H30269",
            DividendQuoteProvider.Xueqiu, "CSIH30269")
        {
            FundDbCode = "h30269.CSI", EfIndexCode = "h30269",
        },
        new("931446", "东证红利低波", "中证东方红红利低波动指数", "931446", "A股", "CNY",
            "中证指数有限公司", DividendIndexProvider.CsIndex, "931446",
            DividendQuoteProvider.Xueqiu, "CSI931446") { EfIndexCode = "931446" },
        new("930955", "红利低波100", "中证红利低波动100指数", "930955", "A股", "CNY",
            "中证指数有限公司", DividendIndexProvider.CsIndex, "930955",
            DividendQuoteProvider.Xueqiu, "CSI930955")
        {
            FundDbCode = "930955.CSI", EfIndexCode = "930955",
        },
        new("spcllhcp", "标普红利低波50", "标普中国A股大盘红利低波50指数", "SPCLLHCP", "A股", "CNY",
            "标普道琼斯指数 · 经 CNBC 行情", DividendIndexProvider.Cnbc, ".SPCLLHCP",
            DividendQuoteProvider.CnbcQuote, ".SPCLLHCP") { XushiluCode = "SPCLLHCP" },
        new("932422", "中证A500红利低波", "中证A500红利低波动指数", "932422", "A股", "CNY",
            "中证指数有限公司", DividendIndexProvider.CsIndex, "932422",
            DividendQuoteProvider.Xueqiu, "CSI932422") { EfIndexCode = "932422" },
        new("hsscsoy", "恒生港股通央企红利", "恒生港股通中国央企红利指数", "HSSCSOY", "港股通", "HKD",
            "恒生指数公司 · 经 CNBC 行情", DividendIndexProvider.Cnbc, ".HSSCSOY",
            DividendQuoteProvider.Xueqiu, "HKHSSCSOY")
        {
            CloseTime = new TimeSpan(16, 0, 0), EfIndexCode = "HSSCSOY",
        },
    ];

    public static DividendIndexInfo Get(string id) =>
        All.FirstOrDefault(x => x.Id == id) ?? throw new ArgumentException($"未知的红利指数：{id}", nameof(id));
}
