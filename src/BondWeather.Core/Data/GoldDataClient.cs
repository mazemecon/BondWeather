using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using BondWeather.Core.Models;
using ExcelDataReader;

namespace BondWeather.Core.Data;

/// <summary>
/// Public data sources behind the 黄金 page:
///  - 金价 (spot gold XAU/USD 分时 + 日线) and 沪金主连 (SHFE gold futures AU0, 分时 + 日线),
///    plus WTI 原油 / COMEX 铜: 新浪财经公开期货行情接口（东方财富行情接口作日线 / 分时回退）.
///  - 美元指数: 美联储 H.10 名义广义美元指数（与 FRED DTWEXBGS 同源；东方财富 DXY 作回退）.
///  - 美债实际利率: US Treasury "Daily Treasury Real Yield Curve Rates" (10 YR).
///  - 全球央行净购金: World Gold Council supply &amp; demand statistics (quarterly central bank demand, tonnes).
///  - 全球地缘政治风险 GPR: Caldara &amp; Iacoviello monthly GPR workbook.
///  - 美国 CPI: IMF data API (IMF.STA CPI, USA total index, monthly).
///  - 全球金矿平均 AISC: World Gold Council / Metals Focus quarterly global average all-in
///    sustaining cost (USD/oz), as republished by the t-goldream production-cost data API
///    (the WGC Goldhub chart endpoint itself requires a login).
///  - 黄金 ETF 资金流: SPDR Gold Shares historical archive (daily tonnes, aggregated to monthly net flows).
///  - CFTC 投机净多头: CFTC Commitments of Traders (COMEX gold 088691, legacy futures only),
///    weekly net non-commercial positioning as published by Tradingster.
/// </summary>
public sealed class GoldDataClient
{
    public const string GoldSecId = "122.XAU";
    public const string ShanghaiGoldSecId = "113.aum";
    private const string DollarIndexSecId = "100.UDI";
    private const string WtiSecId = "102.CL00Y";
    private const string CopperSecId = "101.HG00Y";

    // 新浪财经公开行情（主源）：全球期货日线 / 分时、国内期货日线 / 分时
    private const string SinaGlobalDailyUrl =
        "https://stock2.finance.sina.com.cn/futures/api/jsonp.php/var%20t=/GlobalFuturesService.getGlobalFuturesDailyKLine?symbol={0}";
    private const string SinaGlobalMinLineUrl =
        "https://stock2.finance.sina.com.cn/futures/api/jsonp.php/var%20t=/GlobalFuturesService.getGlobalFuturesMinLine?symbol={0}";
    private const string SinaInnerDailyUrl =
        "https://stock2.finance.sina.com.cn/futures/api/jsonp.php/var%20t=/InnerFuturesNewService.getDailyKLine?symbol={0}";
    private const string SinaInnerMinLineUrl =
        "https://stock2.finance.sina.com.cn/futures/api/jsonp.php/var%20t=/InnerFuturesNewService.getMinLine?symbol={0}";
    private const string SinaReferer = "https://finance.sina.com.cn/";
    private const string SinaGoldSymbol = "XAU";
    private const string SinaCopperSymbol = "HG";
    private const string SinaWtiSymbol = "CL";
    private const string SinaShanghaiGoldSymbol = "AU0";

    // 美联储 H.10 数据包（名义广义美元指数，与 FRED DTWEXBGS 同源）
    private const string FedH10ZipUrl = "https://www.federalreserve.gov/releases/h10/data/FRB_h10_xml.zip";

    private const string KlineUrl =
        "https://push2his.eastmoney.com/api/qt/stock/kline/get?secid={0}&klt=101&fqt=0&beg=19900101&end=20500101&fields1=f1,f2,f3,f4,f5,f6&fields2=f51,f52,f53,f54,f55,f56";

    private const string TrendsUrl =
        "https://push2.eastmoney.com/api/qt/stock/trends2/get?secid={0}&fields1=f1,f2,f3,f4,f5,f6,f7,f8,f9,f10,f11,f12,f13&fields2=f51,f52,f53,f54,f55,f56,f57,f58&iscr=0&ndays=1";

    private const string TreasuryRealYieldUrl =
        "https://home.treasury.gov/resource-center/data-chart-center/interest-rates/daily-treasury-rates.csv/{0}/all?type=daily_treasury_real_yield_curve&field_tdr_date_value={0}&page&_format=csv";

    private const string WgcSupplyDemandPageUrl = "https://www.gold.org/goldhub/data/gold-supply-and-demand-statistics";
    private const string WgcSupplyDemandFallbackUrl = "https://fsapi.gold.org/api/v11/charts/supply-and-demand/44";
    private const string GprWorkbookUrl = "https://www.matteoiacoviello.com/gpr_files/data_gpr_export.xls";
    private const string ImfUsCpiUrl =
        "https://api.imf.org/external/sdmx/2.1/data/IMF.STA,CPI/USA.CPI._T.IX.M?startPeriod=1990-01";
    private const string TgdAiscSeriesUrl = "https://t-goldream.com/api/gold-data/series?ids=210&range=MAX&mode=pct";
    private const string TgdAiscPageUrl = "https://t-goldream.com/gold-production-cost";
    private const string SpdrGldArchiveUrl =
        "https://api.spdrgoldshares.com/api/v1/historical-archive?product=gld&exchange=NYSE&lang=en";
    private const string TradingsterCftcUrl = "https://www.tradingster.com/cot/legacy-futures/088691";

    private const int TreasuryFirstYear = 2003;

    private readonly HttpClient _http;

    public GoldDataClient(HttpClient http) => _http = http;

    // ------------------------------------------------------------------ 金价 ---
    public async Task<List<GoldPricePoint>> GetGoldDailyAsync(CancellationToken ct = default)
        => await GetSinaDailyAsync(SinaGoldSymbol, GoldSecId, ct);

    public async Task<(List<GoldIntradayPoint> Points, double PreClose)> GetGoldIntradayAsync(CancellationToken ct = default)
        => await GetSinaGlobalMinLineOrFallbackAsync(SinaGoldSymbol, GoldSecId, ct);

    public async Task<List<GoldPricePoint>> GetShanghaiGoldDailyAsync(CancellationToken ct = default)
        => await GetSinaInnerDailyAsync(SinaShanghaiGoldSymbol, ShanghaiGoldSecId, ct);

    public async Task<(List<GoldIntradayPoint> Points, double PreClose)> GetShanghaiGoldIntradayAsync(CancellationToken ct = default)
        => await GetSinaInnerMinLineOrFallbackAsync(SinaShanghaiGoldSymbol, ShanghaiGoldSecId, ct);

    public async Task<List<GoldIndicatorPoint>> GetDollarIndexAsync(CancellationToken ct = default)
    {
        try
        {
            var bytes = await GetBytesAsync(FedH10ZipUrl, "https://www.federalreserve.gov/", ct);
            var points = ParseFedH10BroadDollar(bytes);
            if (points.Count > 0) return points;
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            // 失败时回退到东方财富美元指数日线。
        }
        return ToIndicators(await GetKlineAsync(DollarIndexSecId, ct));
    }

    public async Task<List<GoldIndicatorPoint>> GetWtiOilAsync(CancellationToken ct = default)
        => ToIndicators(await GetSinaDailyAsync(SinaWtiSymbol, WtiSecId, ct));

    /// <summary>
    /// COMEX copper futures in USD per pound. 新浪财经 quotes HG in US cents per pound
    /// (e.g. 544.85 = $5.4485/lb), so its closes are divided by 100; the 东方财富 fallback
    /// (101.HG00Y) is already in USD per pound.
    /// </summary>
    public async Task<List<GoldIndicatorPoint>> GetCopperAsync(CancellationToken ct = default)
    {
        var sina = await TryGetSinaDailyAsync(SinaCopperSymbol, ct);
        if (sina.Count > 0)
            return sina.Where(p => p.Close / 100.0 > 0)
                .Select(p => new GoldIndicatorPoint(p.Date, p.Close / 100.0))
                .ToList();
        return ToIndicators(await GetKlineAsync(CopperSecId, ct));
    }

    private async Task<List<GoldPricePoint>> GetSinaDailyAsync(string symbol, string fallbackSecId, CancellationToken ct)
    {
        var sina = await TryGetSinaDailyAsync(symbol, ct);
        if (sina.Count > 0) return sina;
        return await GetKlineAsync(fallbackSecId, ct);
    }

    private async Task<List<GoldPricePoint>> TryGetSinaDailyAsync(string symbol, CancellationToken ct)
    {
        try
        {
            var url = string.Format(CultureInfo.InvariantCulture, SinaGlobalDailyUrl, symbol);
            var script = await GetStringAsync(url, SinaReferer, ct);
            return ParseSinaDaily(script);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            // Caller decides whether to fall back to 东方财富.
            return [];
        }
    }

    private async Task<List<GoldPricePoint>> GetSinaInnerDailyAsync(string symbol, string fallbackSecId, CancellationToken ct)
    {
        try
        {
            var url = string.Format(CultureInfo.InvariantCulture, SinaInnerDailyUrl, symbol);
            var script = await GetStringAsync(url, SinaReferer, ct);
            var points = ParseSinaDaily(script);
            if (points.Count > 0) return points;
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            // 回退到东方财富日线。
        }
        return await GetKlineAsync(fallbackSecId, ct);
    }

    private async Task<(List<GoldIntradayPoint> Points, double PreClose)> GetSinaGlobalMinLineOrFallbackAsync(
        string symbol, string fallbackSecId, CancellationToken ct)
    {
        try
        {
            var url = string.Format(CultureInfo.InvariantCulture, SinaGlobalMinLineUrl, symbol);
            var script = await GetStringAsync(url, SinaReferer, ct);
            var parsed = ParseSinaGlobalMinLine(script);
            if (parsed.Points.Count > 0) return parsed;
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            // 回退到东方财富分时。
        }
        return await GetTrendsAsync(fallbackSecId, ct);
    }

    private async Task<(List<GoldIntradayPoint> Points, double PreClose)> GetSinaInnerMinLineOrFallbackAsync(
        string symbol, string fallbackSecId, CancellationToken ct)
    {
        try
        {
            var url = string.Format(CultureInfo.InvariantCulture, SinaInnerMinLineUrl, symbol);
            var script = await GetStringAsync(url, SinaReferer, ct);
            var parsed = ParseSinaInnerMinLine(script, BeijingClock.Now);
            if (parsed.Points.Count > 0) return parsed;
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            // 回退到东方财富分时。
        }
        return await GetTrendsAsync(fallbackSecId, ct);
    }

    /// <summary>
    /// Parse a Sina futures daily JSONP payload. Global futures use
    /// date/open/high/low/close, domestic futures use d/o/h/l/c.
    /// </summary>
    public static List<GoldPricePoint> ParseSinaDaily(string script)
    {
        var result = new List<GoldPricePoint>();
        if (string.IsNullOrWhiteSpace(script)) return result;
        var start = script.IndexOf('[');
        var end = script.LastIndexOf(']');
        if (start < 0 || end <= start) return result;
        try
        {
            using var document = JsonDocument.Parse(script.Substring(start, end - start + 1));
            if (document.RootElement.ValueKind != JsonValueKind.Array) return result;
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) continue;
                var dateText = ReadString(item, "date") ?? ReadString(item, "d");
                var closeText = ReadString(item, "close") ?? ReadString(item, "c");
                if (dateText is null || closeText is null) continue;
                if (!DateTime.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var date)) continue;
                if (!double.TryParse(closeText, NumberStyles.Float, CultureInfo.InvariantCulture, out var close)) continue;
                if (double.IsNaN(close) || double.IsInfinity(close) || close <= 0) continue;
                result.Add(new GoldPricePoint(date, close));
            }
        }
        catch (JsonException)
        {
            return [];
        }
        return result
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    private static string? ReadString(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    /// <summary>
    /// Parse Sina global futures minute data (getGlobalFuturesMinLine): the first row is
    /// [tradingDate, preClose, market, "", "HH:mm", price, ..., "yyyy-MM-dd HH:mm:ss"],
    /// following rows are ["HH:mm", price, ..., "yyyy-MM-dd HH:mm:ss"].
    /// </summary>
    public static (List<GoldIntradayPoint> Points, double PreClose) ParseSinaGlobalMinLine(string script)
    {
        var points = new List<GoldIntradayPoint>();
        var preClose = 0.0;
        if (string.IsNullOrWhiteSpace(script)) return (points, preClose);
        var start = script.IndexOf('{');
        var end = script.LastIndexOf('}');
        if (start < 0 || end <= start) return (points, preClose);
        try
        {
            using var document = JsonDocument.Parse(script.Substring(start, end - start + 1));
            if (document.RootElement.ValueKind != JsonValueKind.Object) return (points, preClose);
            if (!document.RootElement.TryGetProperty("minLine_1d", out var rows) || rows.ValueKind != JsonValueKind.Array)
                return (points, preClose);
            var first = true;
            foreach (var row in rows.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Array) continue;
                var cells = row.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.String ? x.GetString() ?? "" : "").ToList();
                if (cells.Count < 6) continue;
                var dateTimeText = cells[^1];
                if (!DateTime.TryParseExact(dateTimeText, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var time)) continue;
                var priceText = cells.Count >= 10 ? cells[5] : cells[1];
                if (!double.TryParse(priceText, NumberStyles.Float, CultureInfo.InvariantCulture, out var price)) continue;
                if (double.IsNaN(price) || double.IsInfinity(price) || price <= 0) continue;
                if (first)
                {
                    first = false;
                    if (double.TryParse(cells[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedPreClose) &&
                        parsedPreClose > 0)
                        preClose = parsedPreClose;
                }
                points.Add(new GoldIntradayPoint(time, price));
            }
        }
        catch (JsonException)
        {
            return ([], preClose);
        }
        points = points
            .GroupBy(x => x.Time)
            .Select(g => g.OrderBy(x => x.Time).Last())
            .OrderBy(x => x.Time)
            .ToList();
        return (points, preClose);
    }

    /// <summary>
    /// Parse Sina domestic futures minute data (getMinLine): the first row is
    /// ["HH:mm", price, avg, volume, openInterest, preClose, tradingDate], following rows
    /// are ["HH:mm", price, avg, volume, openInterest]. Night-session times (>= 18:00)
    /// belong to the previous calendar evening.
    /// </summary>
    public static (List<GoldIntradayPoint> Points, double PreClose) ParseSinaInnerMinLine(string script, DateTime now)
    {
        var points = new List<GoldIntradayPoint>();
        var preClose = 0.0;
        if (string.IsNullOrWhiteSpace(script)) return (points, preClose);
        var start = script.IndexOf('[');
        var end = script.LastIndexOf(']');
        if (start < 0 || end <= start) return (points, preClose);
        var tradingDate = now.Date;
        try
        {
            using var document = JsonDocument.Parse(script.Substring(start, end - start + 1));
            if (document.RootElement.ValueKind != JsonValueKind.Array) return (points, preClose);
            var first = true;
            foreach (var row in document.RootElement.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Array) continue;
                var cells = row.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.String ? x.GetString() ?? "" : "").ToList();
                if (cells.Count < 2) continue;
                if (first)
                {
                    first = false;
                    if (cells.Count >= 7 &&
                        DateTime.TryParseExact(cells[6], "yyyy-MM-dd", CultureInfo.InvariantCulture,
                            DateTimeStyles.None, out var parsedDate))
                        tradingDate = parsedDate.Date;
                    if (cells.Count >= 7 &&
                        double.TryParse(cells[5], NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedPre) &&
                        parsedPre > 0)
                        preClose = parsedPre;
                }
                if (!DateTime.TryParseExact(cells[0], "HH:mm", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var timeOfDay)) continue;
                if (!double.TryParse(cells[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var price)) continue;
                if (double.IsNaN(price) || double.IsInfinity(price) || price <= 0) continue;
                var date = timeOfDay.Hour >= 18 ? tradingDate.AddDays(-1) : tradingDate;
                points.Add(new GoldIntradayPoint(date.Add(timeOfDay.TimeOfDay), price));
            }
        }
        catch (JsonException)
        {
            return ([], preClose);
        }
        points = points
            .GroupBy(x => x.Time)
            .Select(g => g.OrderBy(x => x.Time).Last())
            .OrderBy(x => x.Time)
            .ToList();
        return (points, preClose);
    }

    /// <summary>
    /// Parse the Federal Reserve H.10 XML package and keep the daily Nominal Broad Dollar
    /// Index series (FX="BRD", SERIES_NAME="JRXWTFB_N.B", 1997-01=100).
    /// </summary>
    public static List<GoldIndicatorPoint> ParseFedH10BroadDollar(byte[] zipBytes)
    {
        var result = new List<GoldIndicatorPoint>();
        if (zipBytes.Length == 0) return result;
        using var memory = new MemoryStream(zipBytes, writable: false);
        using var archive = new ZipArchive(memory, ZipArchiveMode.Read);
        var entry = archive.Entries.FirstOrDefault(e =>
                        string.Equals(e.Name, "H10_data.xml", StringComparison.OrdinalIgnoreCase))
                    ?? archive.Entries.FirstOrDefault(e =>
                        e.Name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) &&
                        !e.Name.Contains("xsd", StringComparison.OrdinalIgnoreCase));
        if (entry is null) return result;
        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            IgnoreComments = true,
            IgnoreWhitespace = true,
        });
        var inBroad = false;
        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element) continue;
            if (reader.LocalName == "Series")
            {
                inBroad = string.Equals(reader.GetAttribute("FX"), "BRD", StringComparison.OrdinalIgnoreCase) &&
                          string.Equals(reader.GetAttribute("SERIES_NAME"), "JRXWTFB_N.B", StringComparison.OrdinalIgnoreCase);
                continue;
            }
            if (!inBroad || reader.LocalName != "Obs") continue;
            var period = reader.GetAttribute("TIME_PERIOD");
            var rawValue = reader.GetAttribute("OBS_VALUE");
            if (string.IsNullOrWhiteSpace(period) || string.IsNullOrWhiteSpace(rawValue)) continue;
            if (!DateTime.TryParseExact(period, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date)) continue;
            if (!double.TryParse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) continue;
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0 || value > 1000) continue;
            result.Add(new GoldIndicatorPoint(date.Date, value));
        }
        return result
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    private async Task<(List<GoldIntradayPoint> Points, double PreClose)> GetTrendsAsync(string secid, CancellationToken ct)
    {
        var url = string.Format(CultureInfo.InvariantCulture, TrendsUrl, secid);
        var json = await GetStringAsync(url, "https://quote.eastmoney.com/", ct);
        return ParseEastmoneyTrends(json);
    }

    private async Task<List<GoldPricePoint>> GetKlineAsync(string secid, CancellationToken ct)
    {
        var url = string.Format(CultureInfo.InvariantCulture, KlineUrl, secid);
        var json = await GetStringAsync(url, "https://quote.eastmoney.com/", ct);
        var points = ParseEastmoneyKlines(json);
        if (points.Count == 0)
            throw new InvalidOperationException($"东方财富行情接口没有返回 {secid} 的日线数据。");
        return points;
    }

    private static List<GoldIndicatorPoint> ToIndicators(List<GoldPricePoint> points) =>
        points.Select(p => new GoldIndicatorPoint(p.Date, p.Close)).ToList();

    /// <summary>Parse an Eastmoney kline payload into ascending daily closes (f51 date, f53 close).</summary>
    public static List<GoldPricePoint> ParseEastmoneyKlines(string json)
    {
        var result = new List<GoldPricePoint>();
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object) return result;
        if (!document.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object)
            return result;
        if (!data.TryGetProperty("klines", out var klines) || klines.ValueKind != JsonValueKind.Array)
            return result;
        foreach (var item in klines.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String) continue;
            var parts = (item.GetString() ?? "").Split(',');
            if (parts.Length < 3) continue;
            if (!DateTime.TryParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date)) continue;
            if (!double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var close)) continue;
            if (double.IsNaN(close) || double.IsInfinity(close) || close <= 0) continue;
            result.Add(new GoldPricePoint(date, close));
        }
        return result
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    /// <summary>
    /// Parse an Eastmoney trends2 payload into minute closes (f51 "yyyy-MM-dd HH:mm",
    /// f53 close) plus the previous close from data.preClose.
    /// </summary>
    public static (List<GoldIntradayPoint> Points, double PreClose) ParseEastmoneyTrends(string json)
    {
        var points = new List<GoldIntradayPoint>();
        var preClose = 0.0;
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            return (points, preClose);
        if (!document.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object)
            return (points, preClose);
        if (data.TryGetProperty("preClose", out var preCloseElement) && preCloseElement.ValueKind == JsonValueKind.Number)
            preClose = preCloseElement.GetDouble();
        if (!data.TryGetProperty("trends", out var trends) || trends.ValueKind != JsonValueKind.Array)
            return (points, preClose);
        foreach (var item in trends.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String) continue;
            var parts = (item.GetString() ?? "").Split(',');
            if (parts.Length < 3) continue;
            if (!DateTime.TryParseExact(parts[0], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var time)) continue;
            if (!double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var close)) continue;
            if (double.IsNaN(close) || double.IsInfinity(close) || close <= 0) continue;
            points.Add(new GoldIntradayPoint(time, close));
        }
        points = points
            .GroupBy(x => x.Time)
            .Select(g => g.OrderBy(x => x.Time).Last())
            .OrderBy(x => x.Time)
            .ToList();
        return (points, preClose);
    }

    // ------------------------------------------------------------- 美债实际利率 ---
    public async Task<List<GoldIndicatorPoint>> GetUsRealYieldAsync(CancellationToken ct = default)
    {
        var lastYear = Math.Max(TreasuryFirstYear, BeijingClock.Now.Year);
        var years = Enumerable.Range(TreasuryFirstYear, lastYear - TreasuryFirstYear + 1).ToList();
        using var gate = new SemaphoreSlim(4, 4);
        var errors = new List<string>();
        var tasks = years.Select(async year =>
        {
            await gate.WaitAsync(ct);
            try
            {
                var url = string.Format(CultureInfo.InvariantCulture, TreasuryRealYieldUrl, year);
                var csv = await GetStringAsync(url, null, ct);
                return ParseTreasuryRealYieldCsv(csv);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                lock (errors) errors.Add($"{year}: {ex.Message}");
                return [];
            }
            finally
            {
                gate.Release();
            }
        }).ToList();
        var results = await Task.WhenAll(tasks);
        var merged = results.SelectMany(x => x)
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
        if (merged.Count == 0)
            throw new InvalidOperationException("美国财政部实际收益率曲线接口没有返回可用数据。" +
                (errors.Count > 0 ? "（" + errors[0] + "）" : ""));
        return merged;
    }

    /// <summary>Parse a US Treasury real yield curve CSV and keep the "10 YR" column.</summary>
    public static List<GoldIndicatorPoint> ParseTreasuryRealYieldCsv(string csv)
    {
        var result = new List<GoldIndicatorPoint>();
        if (string.IsNullOrWhiteSpace(csv)) return result;
        var lines = csv.Split('\n');
        var headerIndex = -1;
        var column = -1;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0) continue;
            var headers = line.Split(',').Select(h => h.Trim().Trim('"').Trim()).ToList();
            var idx = headers.FindIndex(h => string.Equals(h, "10 YR", StringComparison.OrdinalIgnoreCase));
            if (idx >= 0)
            {
                headerIndex = i;
                column = idx;
                break;
            }
        }
        if (headerIndex < 0) return result;
        for (var i = headerIndex + 1; i < lines.Length; i++)
        {
            var line = lines[i].Trim().TrimEnd('\r');
            if (line.Length == 0) continue;
            var parts = line.Split(',');
            if (parts.Length <= column) continue;
            var dateText = parts[0].Trim().Trim('"');
            if (!DateTime.TryParseExact(dateText, "M/d/yyyy", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date)) continue;
            var valueText = parts[column].Trim().Trim('"');
            if (!double.TryParse(valueText, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) continue;
            if (double.IsNaN(value) || double.IsInfinity(value) || value < -10 || value > 25) continue;
            result.Add(new GoldIndicatorPoint(date, value));
        }
        return result
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    // ------------------------------------- 全球金矿平均 AISC（WGC / Metals Focus）---
    public async Task<List<GoldIndicatorPoint>> GetGoldAiscAsync(CancellationToken ct = default)
    {
        var json = await GetStringAsync(TgdAiscSeriesUrl, TgdAiscPageUrl, ct);
        string html;
        try
        {
            html = await GetStringAsync(TgdAiscPageUrl, null, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            html = "";
        }
        var points = ParseGoldAiscSeries(json, html);
        if (points.Count == 0)
            throw new InvalidOperationException("世界黄金协会（WGC）全球金矿平均 AISC 数据没有返回可用数据。");
        return points;
    }

    /// <summary>
    /// Parse the t-goldream gold-data series API payload for "cost-aisc": points are
    /// [yyyy-MM-dd, cumulative % change vs Q1 2012] (58 quarters since 2012Q1).
    /// </summary>
    public static List<(DateTime Date, double Pct)> ParseAiscSeriesPoints(string json)
    {
        var result = new List<(DateTime Date, double Pct)>();
        if (string.IsNullOrWhiteSpace(json)) return result;
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return result;
        }
        using var _ = document;
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object) return result;
        if (!root.TryGetProperty("series", out var seriesArray) || seriesArray.ValueKind != JsonValueKind.Array)
            return result;
        JsonElement chosen = default;
        foreach (var item in seriesArray.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var slug = item.TryGetProperty("slug", out var slugElement) && slugElement.ValueKind == JsonValueKind.String
                ? slugElement.GetString() ?? ""
                : "";
            if (chosen.ValueKind != JsonValueKind.Object) chosen = item;
            if (string.Equals(slug, "cost-aisc", StringComparison.OrdinalIgnoreCase))
            {
                chosen = item;
                break;
            }
        }
        if (chosen.ValueKind != JsonValueKind.Object) return result;
        if (!chosen.TryGetProperty("points", out var points) || points.ValueKind != JsonValueKind.Array) return result;
        foreach (var row in points.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Array) continue;
            var cells = row.EnumerateArray().ToList();
            if (cells.Count < 2) continue;
            if (cells[0].ValueKind != JsonValueKind.String) continue;
            if (!DateTime.TryParseExact(cells[0].GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date)) continue;
            double pct;
            if (cells[1].ValueKind == JsonValueKind.Number) pct = cells[1].GetDouble();
            else if (cells[1].ValueKind == JsonValueKind.String &&
                     double.TryParse(cells[1].GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
                pct = parsed;
            else continue;
            if (double.IsNaN(pct) || double.IsInfinity(pct) || pct < -100 || pct > 100000) continue;
            result.Add((date.Date, pct));
        }
        return result
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    /// <summary>
    /// Parse the latest quarter and global average AISC (USD/oz) from the production-cost
    /// page's quarterly table (first row, e.g. Q2 2026 → 1,929.54).
    /// </summary>
    public static (DateTime QuarterEnd, double Value) ParseAiscLatestQuarter(string html)
    {
        if (string.IsNullOrWhiteSpace(html)) return (default, 0);
        var match = Regex.Match(html, @"<td>\s*Q([1-4])\s+(\d{4})\s*</td>\s*<td[^>]*>\s*([0-9][0-9,]*\.?[0-9]*)\s*</td>",
            RegexOptions.IgnoreCase);
        if (!match.Success) return (default, 0);
        if (!int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var quarter)) return (default, 0);
        if (!int.TryParse(match.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var year)) return (default, 0);
        if (year < 2000 || year > 2200 || quarter < 1 || quarter > 4) return (default, 0);
        if (!double.TryParse(match.Groups[3].Value.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) return (default, 0);
        if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0) return (default, 0);
        var month = quarter * 3;
        return (new DateTime(year, month, DateTime.DaysInMonth(year, month)), value);
    }

    /// <summary>Parse the "最新季度AISC" headline value from the production-cost page.</summary>
    public static double ParseAiscHeadlineValue(string html)
    {
        if (string.IsNullOrWhiteSpace(html)) return 0;
        var match = Regex.Match(html,
            @"最新季度AISC\s*</span>\s*<span[^>]*>\s*\$?\s*([0-9][0-9,]*\.?[0-9]*)",
            RegexOptions.IgnoreCase);
        if (!match.Success) return 0;
        if (!double.TryParse(match.Groups[1].Value.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            return 0;
        return double.IsNaN(value) || double.IsInfinity(value) || value <= 0 ? 0 : value;
    }

    /// <summary>
    /// Rebuild absolute quarterly AISC levels from the cumulative-% series and the latest
    /// quarter's value: base(Q1 2012) = latest ÷ (1 + last %); each level = base × (1 + %).
    /// Returns an empty list when the page and the API disagree on the latest quarter or
    /// the implied base is implausible.
    /// </summary>
    public static List<GoldIndicatorPoint> ParseGoldAiscSeries(string seriesJson, string pageHtml)
    {
        var result = new List<GoldIndicatorPoint>();
        var raw = ParseAiscSeriesPoints(seriesJson);
        if (raw.Count == 0) return result;
        var latest = ParseAiscLatestQuarter(pageHtml);
        if (latest.Value <= 0)
        {
            var headline = ParseAiscHeadlineValue(pageHtml);
            if (headline <= 0) return result;
            latest = (raw[^1].Date, headline);
        }
        var match = raw.FirstOrDefault(p => p.Date.Date == latest.QuarterEnd.Date);
        if (match.Date == default) return result;
        var baseValue = latest.Value / (1.0 + match.Pct / 100.0);
        if (double.IsNaN(baseValue) || double.IsInfinity(baseValue) || baseValue < 200 || baseValue > 5000) return result;
        foreach (var point in raw)
        {
            var value = Math.Round(baseValue * (1.0 + point.Pct / 100.0), 2);
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0) continue;
            result.Add(new GoldIndicatorPoint(point.Date.Date, value));
        }
        return result;
    }

    // ------------------------------------------------------------ 地缘风险 GPR ---
    public async Task<List<GoldIndicatorPoint>> GetGlobalCentralBankDemandAsync(CancellationToken ct = default)
    {
        string? endpoint = null;
        try
        {
            var html = await GetStringAsync(WgcSupplyDemandPageUrl, "https://www.gold.org/", ct);
            endpoint = ExtractWgcSupplyDemandEndpoint(html);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Fall back to the stable supply-and-demand chart endpoint below.
        }
        endpoint ??= WgcSupplyDemandFallbackUrl;
        var json = await GetStringAsync(endpoint, WgcSupplyDemandPageUrl, ct);
        var points = ParseWgcCentralBankDemand(json);
        if (points.Count == 0)
            throw new InvalidOperationException("世界黄金协会（WGC）季度央行净购金数据没有返回可用数据。");
        return points;
    }

    /// <summary>Extract the current supply-and-demand chart API URL from the WGC data page.</summary>
    public static string? ExtractWgcSupplyDemandEndpoint(string html)
    {
        if (string.IsNullOrWhiteSpace(html)) return null;
        var match = Regex.Match(html, "data-chart-data-endpoint=\"(https://fsapi\\.gold\\.org/[^\"]+)\"",
            RegexOptions.IgnoreCase);
        if (!match.Success) return null;
        var url = match.Groups[1].Value.Trim();
        return url.Contains("/supply-and-demand/", StringComparison.OrdinalIgnoreCase) ? url : null;
    }

    /// <summary>
    /// Parse the WGC supply &amp; demand chart JSON: Demand_Quarterly → "Central banks"
    /// series (tonnes, quarterly net purchases), categories like "Q3 '26".
    /// </summary>
    public static List<GoldIndicatorPoint> ParseWgcCentralBankDemand(string json)
    {
        var result = new List<GoldIndicatorPoint>();
        if (string.IsNullOrWhiteSpace(json)) return result;
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object) return result;
        if (!root.TryGetProperty("chartData", out var chart) || chart.ValueKind != JsonValueKind.Object) return result;
        if (!chart.TryGetProperty("Demand_Quarterly", out var demand) || demand.ValueKind != JsonValueKind.Object) return result;
        if (!demand.TryGetProperty("categories", out var categories) || categories.ValueKind != JsonValueKind.Array) return result;
        if (!demand.TryGetProperty("series", out var seriesArray) || seriesArray.ValueKind != JsonValueKind.Array) return result;

        JsonElement series = default;
        foreach (var item in seriesArray.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var name = item.TryGetProperty("name", out var nameElement) && nameElement.ValueKind == JsonValueKind.String
                ? nameElement.GetString() ?? ""
                : "";
            if (!name.Contains("central bank", StringComparison.OrdinalIgnoreCase)) continue;
            series = item;
            break;
        }
        if (series.ValueKind != JsonValueKind.Object) return result;
        if (!series.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array) return result;

        var categoryList = categories.EnumerateArray().ToList();
        var dataList = data.EnumerateArray().ToList();
        var count = Math.Min(categoryList.Count, dataList.Count);
        for (var i = 0; i < count; i++)
        {
            if (categoryList[i].ValueKind != JsonValueKind.String) continue;
            var label = (categoryList[i].GetString() ?? "").Trim();
            var match = Regex.Match(label, @"^Q([1-4])\s*'(\d{2})$");
            if (!match.Success) continue;
            if (!int.TryParse(match.Groups[1].Value, out var quarter)) continue;
            if (!int.TryParse(match.Groups[2].Value, out var twoDigitYear)) continue;
            var year = 2000 + twoDigitYear;
            double value;
            if (dataList[i].ValueKind == JsonValueKind.Number)
            {
                value = dataList[i].GetDouble();
            }
            else if (dataList[i].ValueKind == JsonValueKind.String &&
                     double.TryParse(dataList[i].GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
            {
                value = parsed;
            }
            else continue;
            if (double.IsNaN(value) || double.IsInfinity(value)) continue;
            var month = quarter * 3;
            result.Add(new GoldIndicatorPoint(new DateTime(year, month, DateTime.DaysInMonth(year, month)), value));
        }
        return result
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    // ------------------------------------------------------------ 地缘风险 GPR ---
    public async Task<List<GoldIndicatorPoint>> GetGeopoliticalRiskAsync(CancellationToken ct = default)
    {
        var bytes = await GetBytesAsync(GprWorkbookUrl, "https://www.matteoiacoviello.com/", ct);
        var points = ParseGprWorkbook(bytes);
        if (points.Count == 0)
            throw new InvalidOperationException("Caldara & Iacoviello 地缘政治风险（GPR）数据没有返回可用数据。");
        return points;
    }

    /// <summary>
    /// Parse the GPR export workbook (Sheet1: month, GPR, GPRT, GPRA, GPRH ...),
    /// keeping the monthly total GPR index (positive values only).
    /// </summary>
    public static List<GoldIndicatorPoint> ParseGprWorkbook(byte[] bytes)
    {
        var result = new List<GoldIndicatorPoint>();
        if (bytes.Length == 0) return result;
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        using var stream = new MemoryStream(bytes, writable: false);
        using var reader = ExcelReaderFactory.CreateReader(stream, new ExcelReaderConfiguration
        {
            FallbackEncoding = Encoding.GetEncoding(1252),
        });
        if (!reader.Read()) return result; // header row: month, GPR, ...
        while (reader.Read())
        {
            if (reader.FieldCount < 2) continue;
            DateTime date;
            var rawDate = reader.GetValue(0);
            if (rawDate is DateTime dateTime) date = dateTime.Date;
            else if (rawDate is double serial && serial > 0) date = DateTime.FromOADate(serial).Date;
            else continue;

            var rawValue = reader.GetValue(1);
            double value;
            if (rawValue is double d) value = d;
            else if (rawValue is float f) value = f;
            else if (rawValue is string s && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
                value = parsed;
            else continue;
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0) continue;
            if (date.Year < 1900 || date.Year > 2200) continue;
            result.Add(new GoldIndicatorPoint(new DateTime(date.Year, date.Month, 1), value));
        }
        return result
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    // ------------------------------------------------------------ 美国 CPI ---
    public async Task<List<GoldIndicatorPoint>> GetUsCpiAsync(CancellationToken ct = default)
    {
        var xml = await GetStringAsync(ImfUsCpiUrl, "https://data.imf.org/", ct);
        var points = ParseUsCpiXml(xml);
        if (points.Count == 0)
            throw new InvalidOperationException("IMF 美国 CPI 数据源没有返回可用数据。");
        return points;
    }

    /// <summary>Parse IMF SDMX XML observations (TIME_PERIOD "yyyy-Mmm", OBS_VALUE) into monthly CPI points.</summary>
    public static List<GoldIndicatorPoint> ParseUsCpiXml(string xml)
    {
        var result = new List<GoldIndicatorPoint>();
        if (string.IsNullOrWhiteSpace(xml)) return result;
        XDocument document;
        try
        {
            document = XDocument.Parse(xml);
        }
        catch (System.Xml.XmlException)
        {
            return result;
        }
        foreach (var obs in document.Descendants().Where(e => e.Name.LocalName == "Obs"))
        {
            var period = obs.Attribute("TIME_PERIOD")?.Value;
            var rawValue = obs.Attribute("OBS_VALUE")?.Value;
            if (string.IsNullOrWhiteSpace(period) || string.IsNullOrWhiteSpace(rawValue)) continue;
            var match = Regex.Match(period.Trim(), @"^(\d{4})-M(\d{2})$");
            if (!match.Success) continue;
            if (!int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var year)) continue;
            if (!int.TryParse(match.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var month)) continue;
            if (year < 1900 || year > 2200 || month < 1 || month > 12) continue;
            if (!double.TryParse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) continue;
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0) continue;
            result.Add(new GoldIndicatorPoint(new DateTime(year, month, 1), value));
        }
        return result
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    // --------------------------------------------------- 黄金 ETF 资金流（GLD） ---
    public async Task<List<GoldIndicatorPoint>> GetGoldEtfFlowAsync(CancellationToken ct = default)
    {
        var bytes = await GetBytesAsync(SpdrGldArchiveUrl, "https://www.spdrgoldshares.com/", ct);
        var flows = ParseSpdrGldMonthlyFlows(bytes, BeijingClock.Now);
        if (flows.Count == 0)
            throw new InvalidOperationException("SPDR Gold Shares 历史归档没有返回可用数据。");
        return flows;
    }

    /// <summary>
    /// Parse the SPDR Gold Shares historical archive workbook (Date, ... Tonnes of Gold ...)
    /// and aggregate daily holdings into monthly net flows (tonnes). The current incomplete
    /// month is excluded so monthly flows are comparable with completed history.
    /// </summary>
    public static List<GoldIndicatorPoint> ParseSpdrGldMonthlyFlows(byte[] bytes, DateTime asOf)
    {
        var holdings = ParseSpdrGldHoldings(bytes);
        if (holdings.Count < 2) return [];
        var months = holdings
            .GroupBy(x => (x.Date.Year, x.Date.Month))
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
        var flows = new List<GoldIndicatorPoint>();
        for (var i = 1; i < months.Count; i++)
        {
            var current = months[i];
            if (current.Date.Year == asOf.Year && current.Date.Month == asOf.Month) continue;
            var previous = months[i - 1];
            var flow = Math.Round(current.Tonnes - previous.Tonnes, 2);
            flows.Add(new GoldIndicatorPoint(current.Date.Date, flow));
        }
        return flows;
    }

    /// <summary>Parse daily (Date, Tonnes of Gold) rows from the SPDR GLD historical archive workbook.</summary>
    public static List<(DateTime Date, double Tonnes)> ParseSpdrGldHoldings(byte[] bytes)
    {
        var result = new List<(DateTime Date, double Tonnes)>();
        if (bytes.Length == 0) return result;
        using var memory = new MemoryStream(bytes, writable: false);
        using var archive = new ZipArchive(memory, ZipArchiveMode.Read);
        var sharedStrings = ReadSharedStrings(archive);
        var sheets = archive.Entries
            .Where(e => Regex.IsMatch(e.FullName, @"^xl/worksheets/sheet\d+\.xml$"))
            .OrderBy(e => e.FullName.Length)
            .ThenBy(e => e.FullName, StringComparer.Ordinal)
            .ToList();
        foreach (var sheet in sheets)
        {
            using var stream = sheet.Open();
            var doc = XDocument.Load(stream);
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            var rows = ReadSheetRows(doc, ns, sharedStrings);
            var dateCol = -1;
            var tonnesCol = -1;
            var headerRow = -1;
            foreach (var row in rows.OrderBy(r => r.Key))
            {
                foreach (var cell in row.Value)
                {
                    if (string.Equals(cell.Value.Trim(), "Date", StringComparison.OrdinalIgnoreCase))
                    {
                        dateCol = cell.Key;
                        headerRow = row.Key;
                    }
                    else if (cell.Value.Contains("Tonnes", StringComparison.OrdinalIgnoreCase))
                    {
                        tonnesCol = cell.Key;
                    }
                }
                if (dateCol >= 0 && tonnesCol >= 0)
                {
                    headerRow = row.Key;
                    break;
                }
            }
            if (dateCol < 0 || tonnesCol < 0) continue;
            foreach (var row in rows.Where(r => r.Key > headerRow).OrderBy(r => r.Key))
            {
                if (!row.Value.TryGetValue(dateCol, out var dateText) ||
                    !row.Value.TryGetValue(tonnesCol, out var tonnesText)) continue;
                var cleanDate = dateText.Trim();
                if (!DateTime.TryParseExact(cleanDate, "d-MMM-yyyy", CultureInfo.GetCultureInfo("en-US"),
                        DateTimeStyles.None, out var date))
                {
                    if (!DateTime.TryParse(cleanDate, CultureInfo.GetCultureInfo("en-US"),
                            DateTimeStyles.None, out date)) continue;
                }
                if (!double.TryParse(tonnesText.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var tonnes)) continue;
                if (double.IsNaN(tonnes) || double.IsInfinity(tonnes) || tonnes <= 0) continue;
                result.Add((date.Date, tonnes));
            }
            if (result.Count > 0) break;
        }
        return result
            .GroupBy(x => x.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    private static List<string> ReadSharedStrings(ZipArchive archive)
    {
        var sharedStrings = new List<string>();
        var sharedEntry = archive.GetEntry("xl/sharedStrings.xml");
        if (sharedEntry is null) return sharedStrings;
        using var stream = sharedEntry.Open();
        var sharedDoc = XDocument.Load(stream);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        foreach (var si in sharedDoc.Descendants(ns + "si"))
            sharedStrings.Add(string.Concat(si.Descendants(ns + "t").Select(t => t.Value)));
        return sharedStrings;
    }

    private static Dictionary<int, Dictionary<int, string>> ReadSheetRows(
        XDocument doc, XNamespace ns, List<string> sharedStrings)
    {
        var rows = new Dictionary<int, Dictionary<int, string>>();
        foreach (var cell in doc.Descendants(ns + "c"))
        {
            var reference = (string?)cell.Attribute("r");
            if (string.IsNullOrEmpty(reference)) continue;
            var rowIndex = 0;
            var colIndex = 0;
            var inLetters = true;
            foreach (var ch in reference)
            {
                if (char.IsLetter(ch) && inLetters)
                    colIndex = colIndex * 26 + (char.ToUpperInvariant(ch) - 'A' + 1);
                else
                {
                    inLetters = false;
                    if (char.IsDigit(ch)) rowIndex = rowIndex * 10 + (ch - '0');
                }
            }
            var type = (string?)cell.Attribute("t");
            string text;
            if (string.Equals(type, "s", StringComparison.OrdinalIgnoreCase))
            {
                var v = cell.Element(ns + "v")?.Value;
                if (!int.TryParse(v, out var index) || index < 0 || index >= sharedStrings.Count) continue;
                text = sharedStrings[index];
            }
            else if (string.Equals(type, "inlineStr", StringComparison.OrdinalIgnoreCase))
            {
                text = string.Concat(cell.Descendants(ns + "t").Select(t => t.Value));
            }
            else
            {
                text = cell.Element(ns + "v")?.Value ?? "";
            }
            if (string.IsNullOrEmpty(text)) continue;
            if (!rows.TryGetValue(rowIndex, out var columns))
            {
                columns = [];
                rows[rowIndex] = columns;
            }
            columns[colIndex] = text;
        }
        return rows;
    }

    // ------------------------------------------------- CFTC 黄金投机净多头 ---
    public async Task<List<GoldIndicatorPoint>> GetCftcGoldNetLongAsync(CancellationToken ct = default)
    {
        var html = await GetStringAsync(TradingsterCftcUrl, "https://www.tradingster.com/", ct);
        var points = ParseTradingsterCftc(html);
        if (points.Count == 0)
            throw new InvalidOperationException("CFTC 黄金持仓（COMEX 088691）数据没有返回可用数据。");
        return points;
    }

    /// <summary>
    /// Parse Tradingster's COMEX gold legacy futures COT page: the embedded dataNet
    /// array carries weekly non-commercial net positions (contracts).
    /// </summary>
    public static List<GoldIndicatorPoint> ParseTradingsterCftc(string html)
    {
        var result = new List<GoldIndicatorPoint>();
        if (string.IsNullOrWhiteSpace(html)) return result;
        var block = Regex.Match(html, @"var\s+dataNet\s*=\s*\[(.*?)\];", RegexOptions.Singleline);
        if (!block.Success) return result;
        var pattern = new Regex(
            @"date:\s*new Date\('(?<date>\d{4}-\d{2}-\d{2})'\),\s*Commercial:\s*-?\d+(?:\.\d+)?,\s*NonCommercial:\s*(?<net>-?\d+(?:\.\d+)?)",
            RegexOptions.CultureInvariant);
        foreach (Match match in pattern.Matches(block.Groups[1].Value))
        {
            if (!DateTime.TryParseExact(match.Groups["date"].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date)) continue;
            if (!double.TryParse(match.Groups["net"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var net)) continue;
            if (double.IsNaN(net) || double.IsInfinity(net)) continue;
            result.Add(new GoldIndicatorPoint(date.Date, net));
        }
        return result
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    // ------------------------------------------------------------------ HTTP ---
    private async Task<string> GetStringAsync(string url, string? referer, CancellationToken ct)
    {
        using var response = await SendAsync(url, referer, ct);
        var bytes = await response.Content.ReadAsByteArrayAsync(ct);
        var charset = response.Content.Headers.ContentType?.CharSet?.Trim().Trim('"');
        if (!string.IsNullOrEmpty(charset))
        {
            try
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                return Encoding.GetEncoding(charset).GetString(bytes);
            }
            catch (ArgumentException)
            {
                // Unknown charset name — fall through to UTF-8.
            }
            catch (NotSupportedException)
            {
                // Charset not available in this runtime — fall through to UTF-8.
            }
        }
        return Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF');
    }

    private async Task<byte[]> GetBytesAsync(string url, string? referer, CancellationToken ct)
    {
        using var response = await SendAsync(url, referer, ct);
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    private async Task<HttpResponseMessage> SendAsync(string url, string? referer, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (!string.IsNullOrEmpty(referer)) request.Headers.Referrer = new Uri(referer);
        request.Headers.Accept.ParseAdd("*/*");
        var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
        {
            var status = (int)response.StatusCode;
            response.Dispose();
            throw new InvalidOperationException($"数据源返回 HTTP {status}（{new Uri(url).Host}）。");
        }
        return response;
    }
}
