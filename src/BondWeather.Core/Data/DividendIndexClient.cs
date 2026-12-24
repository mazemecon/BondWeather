using System.Globalization;
using System.Text.Json;
using BondWeather.Core.Models;

namespace BondWeather.Core.Data;

/// <summary>
/// Fetches daily close history for the dividend indices whose publishers do not
/// expose a public history endpoint usable by this tool (S&amp;P DJI SPCLLHCP and
/// Hang Seng HSSCSOY). Data comes from CNBC's public chart JSON endpoint, which
/// republishes the official end-of-day index levels. CSI codes are delegated to
/// <see cref="CsIndexClient"/>.
/// </summary>
public sealed class DividendIndexClient
{
    private const string CnbcChartUrl = "https://ts-api.cnbc.com/harmony/app/charts/{0}.json?symbol={1}&offers=false";

    // Tencent public kline endpoint (used by the 成长 section for 创业板指 sz399006).
    // Each request returns at most ~2000 daily bars inside [start, end], so history is
    // fetched in 7-year chunks. Hang Seng indices (恒生互联网 HSIII) use Xueqiu's kline
    // endpoint in DividendQuoteClient instead.
    private const string TencentKlineUrl = "https://web.ifzq.gtimg.cn/appstock/app/fqkline/get?param={0},day,{1:yyyy-MM-dd},{2:yyyy-MM-dd},{3},qfq";
    private const int TencentChunkYears = 7;
    private const int TencentMaxBars = 2000;

    // CNBC range names map to a bar span: "6M" currently returns ~3 years of daily
    // bars, "1Y" ~2 years. Try the longer window first and fall back if it is empty.
    private static readonly string[] CnbcRanges = ["6M", "1Y"];

    private readonly HttpClient _http;
    private readonly CsIndexClient _csIndex;

    public DividendIndexClient(HttpClient http, CsIndexClient csIndex)
    {
        _http = http;
        _csIndex = csIndex;
    }

    public async Task<IReadOnlyList<DividendIndexPoint>> GetHistoryAsync(
        DividendIndexInfo info, DateTime startDate, DateTime endDate, CancellationToken ct = default)
    {
        return info.Provider switch
        {
            DividendIndexProvider.CsIndex =>
                await _csIndex.GetIndexHistoryAsync(info.ProviderSymbol, startDate, endDate, ct),
            DividendIndexProvider.Cnbc => await GetCnbcHistoryAsync(info.ProviderSymbol, startDate, ct),
            DividendIndexProvider.Tencent =>
                await GetTencentHistoryAsync(info.ProviderSymbol, startDate, endDate, ct),
            _ => [],
        };
    }

    /// <summary>
    /// Official daily PE history (indexCsiDsPe) for CSI indices; empty for indices
    /// whose publisher does not offer a PE series through the CSI endpoint.
    /// </summary>
    public Task<IReadOnlyList<DividendPePoint>> GetPeHistoryAsync(
        DividendIndexInfo info, CancellationToken ct = default)
    {
        if (info.Provider != DividendIndexProvider.CsIndex)
            return Task.FromResult<IReadOnlyList<DividendPePoint>>([]);
        return _csIndex.GetIndexPeHistoryAsync(info.ProviderSymbol, ct);
    }

    private async Task<IReadOnlyList<DividendIndexPoint>> GetCnbcHistoryAsync(
        string symbol, DateTime startDate, CancellationToken ct)
    {
        foreach (var range in CnbcRanges)
        {
            var url = string.Format(CultureInfo.InvariantCulture, CnbcChartUrl, range, Uri.EscapeDataString(symbol));
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Referrer = new Uri("https://www.cnbc.com/");
            request.Headers.Accept.ParseAdd("application/json, text/plain, */*");
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode) continue;
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var points = ParseCnbcChart(document.RootElement);
            var visible = points.Where(x => x.Date >= startDate.Date).ToList();
            if (visible.Count > 1) return visible;
            if (points.Count > 1) return points;
        }
        throw new InvalidOperationException($"CNBC 行情接口没有返回 {symbol} 的历史数据。");
    }

    /// <summary>
    /// Fetch daily closes for an index from Tencent's public kline endpoint
    /// (Shenzhen indices such as sz399006).
    /// The endpoint caps a single response at about 2000 bars ending at the requested
    /// end date, so the requested range is walked backwards in 7-year chunks.
    /// </summary>
    private async Task<IReadOnlyList<DividendIndexPoint>> GetTencentHistoryAsync(
        string symbol, DateTime startDate, DateTime endDate, CancellationToken ct)
    {
        var start = startDate.Date;
        var end = endDate.Date;
        if (end < start) return [];
        var byDate = new Dictionary<DateTime, double>();
        var cursor = end;
        while (cursor >= start)
        {
            var chunkStart = cursor.AddYears(-TencentChunkYears).AddDays(1);
            if (chunkStart < start) chunkStart = start;
            var url = string.Format(CultureInfo.InvariantCulture, TencentKlineUrl,
                Uri.EscapeDataString(symbol), chunkStart, cursor, TencentMaxBars);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Referrer = new Uri("https://gu.qq.com/");
            request.Headers.Accept.ParseAdd("application/json, text/plain, */*");
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"腾讯行情接口暂时不可用（HTTP {(int)response.StatusCode}）。", null, response.StatusCode);
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            foreach (var point in ParseTencentKline(document.RootElement, symbol, chunkStart, cursor))
                byDate[point.Date] = point.Close;
            cursor = chunkStart.AddDays(-1);
        }
        return byDate.OrderBy(x => x.Key).Select(x => new DividendIndexPoint(x.Key, x.Value)).ToList();
    }

    /// <summary>
    /// Parse a Tencent kline payload: data.{symbol}.qfqday (or .day) is an array of
    /// [date, open, close, high, low, volume] rows. Only rows inside [start, end] with
    /// a valid close are kept, ascending and de-duplicated by date.
    /// </summary>
    public static List<DividendIndexPoint> ParseTencentKline(JsonElement root, string symbol, DateTime start, DateTime end)
    {
        var result = new List<DividendIndexPoint>();
        if (root.ValueKind != JsonValueKind.Object) return result;
        if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object) return result;
        if (!data.TryGetProperty(symbol, out var symbolData) || symbolData.ValueKind != JsonValueKind.Object) return result;
        if (!TryGetTencentRows(symbolData, out var rows)) return result;
        foreach (var row in rows.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() < 3) continue;
            if (row[0].ValueKind != JsonValueKind.String) continue;
            if (!DateTime.TryParseExact(row[0].GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date)) continue;
            if (date.Date < start.Date || date.Date > end.Date) continue;
            double close;
            if (row[2].ValueKind == JsonValueKind.Number)
            {
                if (!row[2].TryGetDouble(out close)) continue;
            }
            else if (row[2].ValueKind == JsonValueKind.String)
            {
                if (!double.TryParse(row[2].GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out close)) continue;
            }
            else continue;
            if (close <= 0 || close > 1_000_000 || double.IsNaN(close) || double.IsInfinity(close)) continue;
            result.Add(new DividendIndexPoint(date.Date, close));
        }
        return result.GroupBy(x => x.Date).Select(g => g.Last()).OrderBy(x => x.Date).ToList();
    }

    private static bool TryGetTencentRows(JsonElement symbolData, out JsonElement rows)
    {
        foreach (var key in new[] { "qfqday", "day" })
        {
            if (symbolData.TryGetProperty(key, out rows) && rows.ValueKind == JsonValueKind.Array) return true;
        }
        rows = default;
        return false;
    }

    /// <summary>
    /// Parse a CNBC chart payload (barData.priceBars) into ascending daily closes.
    /// tradeTime is "yyyyMMddHHmmss"; close may be a string or a number.
    /// </summary>
    public static List<DividendIndexPoint> ParseCnbcChart(JsonElement root)
    {
        var result = new List<DividendIndexPoint>();
        if (root.ValueKind != JsonValueKind.Object) return result;
        if (!root.TryGetProperty("barData", out var barData) || barData.ValueKind != JsonValueKind.Object) return result;
        if (!barData.TryGetProperty("priceBars", out var bars) || bars.ValueKind != JsonValueKind.Array) return result;
        foreach (var item in bars.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            if (!item.TryGetProperty("tradeTime", out var timeElement) || timeElement.ValueKind != JsonValueKind.String)
                continue;
            var raw = timeElement.GetString() ?? "";
            if (raw.Length < 8 || !DateTime.TryParseExact(raw[..8], "yyyyMMdd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date)) continue;
            if (!item.TryGetProperty("close", out var closeElement)) continue;
            double close;
            if (closeElement.ValueKind == JsonValueKind.String)
            {
                if (!double.TryParse(closeElement.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out close))
                    continue;
            }
            else if (closeElement.ValueKind == JsonValueKind.Number)
            {
                if (!closeElement.TryGetDouble(out close)) continue;
            }
            else continue;
            if (close <= 0 || close > 1_000_000 || double.IsNaN(close) || double.IsInfinity(close)) continue;
            result.Add(new DividendIndexPoint(date, close));
        }
        return result
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }
}
