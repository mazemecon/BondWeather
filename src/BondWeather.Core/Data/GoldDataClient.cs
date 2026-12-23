using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using BondWeather.Core.Models;

namespace BondWeather.Core.Data;

/// <summary>
/// Public data sources behind the 黄金 page:
///  - 金价 (spot gold XAU/USD, 分时 + 日线) and the comparison assets (美元指数, WTI 原油,
///    COMEX 铜): 东方财富 quote endpoints (122.XAU / 100.UDI / 102.CL00Y / 101.HG00Y).
///  - 美债实际利率: US Treasury "Daily Treasury Real Yield Curve Rates" (10 YR), one CSV
///    per calendar year from 2003 (the first year the real curve was published).
///  - 美国 EPU: PolicyUncertainty.com US monthly News-Based Policy Uncertainty Index.
///  - 中国央行黄金储备: IMF IFS monthly series (M.CN.RAFAGOLDV_OZT, via DBnomics, converted
///    from millions of fine troy ounces to 万盎司) merged with the latest official SAFE
///    “官方储备资产” Excel workbooks for the two most recent years.
/// </summary>
public sealed class GoldDataClient
{
    public const string GoldSecId = "122.XAU";
    private const string DollarIndexSecId = "100.UDI";
    private const string WtiSecId = "102.CL00Y";
    private const string CopperSecId = "101.HG00Y";

    private const string KlineUrl =
        "https://push2his.eastmoney.com/api/qt/stock/kline/get?secid={0}&klt=101&fqt=0&beg=19900101&end=20500101&fields1=f1,f2,f3,f4,f5,f6&fields2=f51,f52,f53,f54,f55,f56";

    private const string TrendsUrl =
        "https://push2.eastmoney.com/api/qt/stock/trends2/get?secid={0}&fields1=f1,f2,f3,f4,f5,f6,f7,f8,f9,f10,f11,f12,f13&fields2=f51,f52,f53,f54,f55,f56,f57,f58&iscr=0&ndays=1";

    private const string TreasuryRealYieldUrl =
        "https://home.treasury.gov/resource-center/data-chart-center/interest-rates/daily-treasury-rates.csv/{0}/all?type=daily_treasury_real_yield_curve&field_tdr_date_value={0}&page&_format=csv";

    private const string UsEpuUrl = "https://www.policyuncertainty.com/media/US_Policy_Uncertainty_Data.csv";
    private const string ImfGoldReservesUrl = "https://api.db.nomics.world/v22/series/IMF/IFS/M.CN.RAFAGOLDV_OZT?observations=1";
    private const string SafeReserveListUrl = "https://www.safe.gov.cn/safe/whcb/index.html";

    private const int TreasuryFirstYear = 2003;
    private const int SafeRecentYears = 2;

    private readonly HttpClient _http;

    public GoldDataClient(HttpClient http) => _http = http;

    // ------------------------------------------------------------------ 金价 ---
    public async Task<List<GoldPricePoint>> GetGoldDailyAsync(CancellationToken ct = default)
        => await GetKlineAsync(GoldSecId, ct);

    public async Task<(List<GoldIntradayPoint> Points, double PreClose)> GetGoldIntradayAsync(CancellationToken ct = default)
    {
        var url = string.Format(CultureInfo.InvariantCulture, TrendsUrl, GoldSecId);
        var json = await GetStringAsync(url, "https://quote.eastmoney.com/", ct);
        return ParseEastmoneyTrends(json);
    }

    public async Task<List<GoldIndicatorPoint>> GetDollarIndexAsync(CancellationToken ct = default)
        => ToIndicators(await GetKlineAsync(DollarIndexSecId, ct));

    public async Task<List<GoldIndicatorPoint>> GetWtiOilAsync(CancellationToken ct = default)
        => ToIndicators(await GetKlineAsync(WtiSecId, ct));

    public async Task<List<GoldIndicatorPoint>> GetCopperAsync(CancellationToken ct = default)
        => ToIndicators(await GetKlineAsync(CopperSecId, ct));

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

    // -------------------------------------------------------------- 美国 EPU ---
    public async Task<List<GoldIndicatorPoint>> GetUsEpuAsync(CancellationToken ct = default)
    {
        var csv = await GetStringAsync(UsEpuUrl, null, ct);
        var points = ParseUsEpuCsv(csv);
        if (points.Count == 0)
            throw new InvalidOperationException("美国 EPU 数据源没有返回可用数据。");
        return points;
    }

    /// <summary>Parse the PolicyUncertainty.com US monthly News-Based EPU CSV.</summary>
    public static List<GoldIndicatorPoint> ParseUsEpuCsv(string csv)
    {
        var result = new List<GoldIndicatorPoint>();
        if (string.IsNullOrWhiteSpace(csv)) return result;
        var lines = csv.Split('\n');
        foreach (var raw in lines.Skip(1))
        {
            var line = raw.Trim().TrimStart('\uFEFF');
            if (line.Length == 0) continue;
            var parts = line.Split(',');
            if (parts.Length < 3) continue;
            if (!int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var year)) continue;
            if (!int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var month)) continue;
            if (year < 1900 || year > 2200 || month < 1 || month > 12) continue;
            if (!double.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) continue;
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0) continue;
            result.Add(new GoldIndicatorPoint(new DateTime(year, month, 1), value));
        }
        return result
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    // --------------------------------------------------------- 中国央行黄金储备 ---
    public async Task<List<GoldIndicatorPoint>> GetChinaGoldReservesAsync(CancellationToken ct = default)
    {
        var byMonth = new SortedDictionary<DateTime, double>();
        string? imfError = null;
        try
        {
            var json = await GetStringAsync(ImfGoldReservesUrl, null, ct);
            foreach (var point in ParseImfGoldReserves(json)) byMonth[point.Date] = point.Value;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            imfError = ex.Message;
        }
        try
        {
            var recent = await GetSafeRecentReservesAsync(ct);
            foreach (var point in recent) byMonth[point.Date] = point.Value;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (byMonth.Count == 0) throw new InvalidOperationException("中国央行黄金储备数据源不可用。" + ex.Message);
        }
        if (byMonth.Count == 0)
            throw new InvalidOperationException("IMF 黄金储备序列没有返回可用数据。" + (imfError ?? ""));
        return byMonth.Select(kv => new GoldIndicatorPoint(kv.Key, kv.Value)).ToList();
    }

    /// <summary>Parse IMF IFS M.CN.RAFAGOLDV_OZT (millions of fine troy ounces) into 万盎司 levels.</summary>
    public static List<GoldIndicatorPoint> ParseImfGoldReserves(string json)
    {
        var result = new List<GoldIndicatorPoint>();
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object) return result;
        if (!document.RootElement.TryGetProperty("series", out var series) ||
            series.ValueKind != JsonValueKind.Object) return result;
        if (!series.TryGetProperty("docs", out var docs) || docs.ValueKind != JsonValueKind.Array) return result;
        var doc = docs.EnumerateArray().FirstOrDefault();
        if (doc.ValueKind != JsonValueKind.Object) return result;
        if (!doc.TryGetProperty("period", out var periods) || periods.ValueKind != JsonValueKind.Array) return result;
        if (!doc.TryGetProperty("value", out var values) || values.ValueKind != JsonValueKind.Array) return result;
        var periodsList = periods.EnumerateArray().ToList();
        var valuesList = values.EnumerateArray().ToList();
        var count = Math.Min(periodsList.Count, valuesList.Count);
        for (var i = 0; i < count; i++)
        {
            if (periodsList[i].ValueKind != JsonValueKind.String) continue;
            var period = periodsList[i].GetString() ?? "";
            if (period.Length < 7) continue;
            if (!int.TryParse(period.AsSpan(0, 4), NumberStyles.Integer, CultureInfo.InvariantCulture, out var year)) continue;
            if (!int.TryParse(period.AsSpan(5, 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out var month)) continue;
            if (year < 1900 || month < 1 || month > 12) continue;
            double value;
            if (valuesList[i].ValueKind == JsonValueKind.Number)
            {
                value = valuesList[i].GetDouble();
            }
            else if (valuesList[i].ValueKind == JsonValueKind.String)
            {
                if (!double.TryParse(valuesList[i].GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                    continue;
            }
            else continue;
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0) continue;
            // 1 million fine troy ounces = 100 万盎司.
            result.Add(new GoldIndicatorPoint(new DateTime(year, month, 1), Math.Round(value * 100.0, 2)));
        }
        return result
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    private async Task<List<GoldIndicatorPoint>> GetSafeRecentReservesAsync(CancellationToken ct)
    {
        var result = new List<GoldIndicatorPoint>();
        var listHtml = await GetStringAsync(SafeReserveListUrl, "https://www.safe.gov.cn/", ct);
        var baseUri = new Uri("https://www.safe.gov.cn/");
        var pages = new List<(int Year, string Url)>();
        foreach (Match match in Regex.Matches(listHtml,
                     "<a[^>]+href=[\"']([^\"']+)[\"'][^>]*>(.*?)</a>", RegexOptions.Singleline | RegexOptions.IgnoreCase))
        {
            var text = Regex.Replace(match.Groups[2].Value, "<[^>]+>", " ");
            text = Regex.Replace(text, "\\s+", " ").Trim();
            var yearMatch = Regex.Match(text, @"官方储备资产\s*[（(]\s*(\d{4})\s*年\s*[)）]");
            if (!yearMatch.Success) continue;
            if (!int.TryParse(yearMatch.Groups[1].Value, out var year)) continue;
            if (!Uri.TryCreate(baseUri, match.Groups[1].Value, out var uri)) continue;
            pages.Add((year, uri.ToString()));
        }
        foreach (var (year, pageUrl) in pages.OrderByDescending(p => p.Year).Take(SafeRecentYears))
        {
            try
            {
                var pageHtml = await GetStringAsync(pageUrl, "https://www.safe.gov.cn/", ct);
                var xlsxMatch = Regex.Match(pageHtml, "href=[\"']([^\"']+\\.xlsx)[\"']", RegexOptions.IgnoreCase);
                if (!xlsxMatch.Success) continue;
                if (!Uri.TryCreate(new Uri(pageUrl), xlsxMatch.Groups[1].Value, out var xlsxUri)) continue;
                var bytes = await GetBytesAsync(xlsxUri.ToString(), pageUrl, ct);
                var monthly = ParseSafeGoldWorkbook(bytes);
                for (var i = 0; i < monthly.Count; i++)
                    result.Add(new GoldIndicatorPoint(new DateTime(year, i + 1, 1), monthly[i]));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Keep going with the remaining year page; the IMF series still covers history.
            }
        }
        return result
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    /// <summary>
    /// Extract the monthly gold-reserve series (万盎司, Jan..latest) from a SAFE
    /// “官方储备资产” .xlsx workbook. Each month's value appears twice in the Gold row
    /// (USD and SDR columns), so every second cell is taken in sheet order.
    /// </summary>
    public static List<double> ParseSafeGoldWorkbook(byte[] bytes)
    {
        using var memory = new MemoryStream(bytes, writable: false);
        using var archive = new ZipArchive(memory, ZipArchiveMode.Read);
        var sharedStrings = new List<string>();
        var sharedEntry = archive.GetEntry("xl/sharedStrings.xml");
        if (sharedEntry is not null)
        {
            using var stream = sharedEntry.Open();
            var sharedDoc = XDocument.Load(stream);
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            foreach (var si in sharedDoc.Descendants(ns + "si"))
                sharedStrings.Add(string.Concat(si.Descendants(ns + "t").Select(t => t.Value)));
        }
        var sheets = archive.Entries
            .Where(e => Regex.IsMatch(e.FullName, @"^xl/worksheets/sheet\d+\.xml$"))
            .OrderBy(e => e.FullName, StringComparer.Ordinal)
            .ToList();
        foreach (var sheet in sheets)
        {
            using var stream = sheet.Open();
            var doc = XDocument.Load(stream);
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            var rows = new Dictionary<int, List<(int Col, string Text)>>();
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
                if (!rows.TryGetValue(rowIndex, out var cells))
                {
                    cells = [];
                    rows[rowIndex] = cells;
                }
                cells.Add((colIndex, text));
            }
            List<(int Col, string Text)>? best = null;
            foreach (var cells in rows.Values)
            {
                var goldCells = cells.Where(c => c.Text.Contains("万盎司", StringComparison.Ordinal)).ToList();
                if (goldCells.Count >= 2 && (best is null || goldCells.Count > best.Count))
                    best = goldCells;
            }
            if (best is null) continue;
            var raw = new List<double>();
            foreach (var cell in best.OrderBy(c => c.Col))
            {
                var match = Regex.Match(cell.Text, @"(\d[\d,]*)\s*万盎司");
                if (!match.Success) continue;
                if (!double.TryParse(match.Groups[1].Value.Replace(",", ""), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out var value)) continue;
                raw.Add(value);
            }
            if (raw.Count < 2) continue;
            var monthly = new List<double>();
            for (var i = 0; i + 1 < raw.Count; i += 2) monthly.Add(raw[i]);
            if (monthly.Count > 0) return monthly;
        }
        return [];
    }

    // ------------------------------------------------------------------ HTTP ---
    private async Task<string> GetStringAsync(string url, string? referer, CancellationToken ct)
    {
        using var response = await SendAsync(url, referer, ct);
        return await response.Content.ReadAsStringAsync(ct);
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
