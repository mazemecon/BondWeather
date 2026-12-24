using System.Globalization;
using System.Net;
using System.Text.Json;
using BondWeather.Core.Models;

namespace BondWeather.Core.Data;

/// <summary>
/// Intraday real-time quotes for the six dividend indices, plus Xueqiu daily
/// history for Hang Seng indices (such as 恒生互联网科技业指数 HSIII in the 成长 page).
/// Indices covered by Xueqiu's public quote endpoint include the four CSI custom
/// codes and the Hang Seng HSSCSOY / HSIII; S&amp;P DJI SPCLLHCP is covered by
/// CNBC's quote service. Xueqiu requires a session cookie, obtained lazily from
/// its home page and refreshed automatically when the endpoint reports an expired
/// session. Both quote and minute endpoints return Beijing-time data once
/// timestamps are converted, matching the daily series and BeijingClock.
/// </summary>
public sealed class DividendQuoteClient
{
    private const string XueqiuHomeUrl = "https://xueqiu.com/";
    private const string XueqiuQuoteUrl = "https://stock.xueqiu.com/v5/stock/quote.json?symbol={0}";
    private const string XueqiuMinuteUrl = "https://stock.xueqiu.com/v5/stock/chart/minute.json?symbol={0}&period=1d";
    private const string XueqiuKlineUrl =
        "https://stock.xueqiu.com/v5/stock/chart/kline.json?symbol={0}&begin={1}&period=day&type=before&count={2}&indicator=kline";
    private const int XueqiuKlinePageSize = 1000;
    private const string CnbcQuoteUrl =
        "https://quote.cnbc.com/quote-html-webservice/restQuote/symbolType/symbol?symbols={0}" +
        "&requestMethod=itv&noform=1&partnerId=2&fund=1&exthrs=1&output=json&events=1";

    private static readonly TimeSpan BeijingOffset = TimeSpan.FromHours(8);

    private readonly HttpClient _http;
    private readonly SemaphoreSlim _authGate = new(1, 1);
    private readonly SemaphoreSlim _quoteGate = new(4, 4);
    private volatile bool _xueqiuSessionReady;

    public DividendQuoteClient(HttpClient http) => _http = http;

    /// <summary>
    /// Fetch real-time quotes for every index in <paramref name="infos"/> that has a
    /// quote provider. Individual failures are omitted; callers compare the returned
    /// count with the catalog.
    /// </summary>
    public async Task<IReadOnlyList<DividendQuote>> GetQuotesAsync(
        IEnumerable<DividendIndexInfo> infos, CancellationToken ct = default)
    {
        var tasks = infos
            .Where(x => x.QuoteProvider != DividendQuoteProvider.None)
            .Select(async info =>
            {
                await _quoteGate.WaitAsync(ct);
                try
                {
                    return await GetQuoteAsync(info, ct);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && ct.IsCancellationRequested))
                {
                    return null;
                }
                finally
                {
                    _quoteGate.Release();
                }
            });
        var results = await Task.WhenAll(tasks);
        return results.Where(x => x is not null).Select(x => x!).ToList();
    }

    /// <summary>
    /// Fetch today's minute series for every index covered by Xueqiu. Returns an
    /// empty list for indices without an intraday source (SPCLLHCP).
    /// </summary>
    public async Task<IReadOnlyList<DividendIntradaySeries>> GetIntradayAsync(
        IEnumerable<DividendIndexInfo> infos, CancellationToken ct = default)
    {
        var tasks = infos
            .Where(x => x.QuoteProvider == DividendQuoteProvider.Xueqiu)
            .Select(async info =>
            {
                await _quoteGate.WaitAsync(ct);
                try
                {
                    return await GetXueqiuIntradayAsync(info, ct);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && ct.IsCancellationRequested))
                {
                    return null;
                }
                finally
                {
                    _quoteGate.Release();
                }
            });
        var results = await Task.WhenAll(tasks);
        return results.Where(x => x is not null).Select(x => x!).ToList();
    }

    /// <summary>
    /// Fetch daily closes for a Hang Seng index whose history is served by Xueqiu's
    /// public chart kline endpoint (e.g. 恒生互联网科技业指数 HKHSIII). Each page
    /// returns at most 1,000 bars, so the series is walked backwards page by page
    /// until it covers <paramref name="startDate"/> or runs out of bars.
    /// </summary>
    public async Task<IReadOnlyList<DividendIndexPoint>> GetDailyHistoryAsync(
        DividendIndexInfo info, DateTime startDate, DateTime endDate, CancellationToken ct = default)
    {
        var start = startDate.Date;
        var end = endDate.Date;
        if (end < start) return [];
        var byDate = new Dictionary<DateTime, double>();
        var begin = new DateTimeOffset(end, BeijingOffset).AddDays(1).AddMilliseconds(-1).ToUnixTimeMilliseconds();
        while (true)
        {
            var url = string.Format(CultureInfo.InvariantCulture, XueqiuKlineUrl,
                Uri.EscapeDataString(info.QuoteSymbol), begin, -XueqiuKlinePageSize);
            using var document = await GetXueqiuJsonAsync(url, ct);
            var page = ParseXueqiuKline(document.RootElement, DateTime.MinValue, DateTime.MaxValue);
            if (page.Count == 0) break;
            foreach (var point in page)
                if (point.Date >= start && point.Date <= end)
                    byDate[point.Date] = point.Close;
            var earliest = page[0].Date;
            if (earliest <= start || page.Count < XueqiuKlinePageSize) break;
            begin = new DateTimeOffset(earliest, BeijingOffset).ToUnixTimeMilliseconds() - 1;
        }
        if (byDate.Count == 0)
            throw new InvalidOperationException($"雪球行情接口没有返回 {info.QuoteSymbol} 的历史数据。");
        return byDate.OrderBy(x => x.Key).Select(x => new DividendIndexPoint(x.Key, x.Value)).ToList();
    }

    private Task<DividendQuote?> GetQuoteAsync(DividendIndexInfo info, CancellationToken ct)
    {
        return info.QuoteProvider switch
        {
            DividendQuoteProvider.Xueqiu => GetXueqiuQuoteAsync(info, ct),
            DividendQuoteProvider.CnbcQuote => GetCnbcQuoteAsync(info, ct),
            _ => Task.FromResult<DividendQuote?>(null),
        };
    }

    private async Task<DividendQuote?> GetXueqiuQuoteAsync(DividendIndexInfo info, CancellationToken ct)
    {
        var url = string.Format(CultureInfo.InvariantCulture, XueqiuQuoteUrl, Uri.EscapeDataString(info.QuoteSymbol));
        using var document = await GetXueqiuJsonAsync(url, ct);
        return ParseXueqiuQuote(info.Id, document.RootElement);
    }

    private async Task<DividendIntradaySeries?> GetXueqiuIntradayAsync(DividendIndexInfo info, CancellationToken ct)
    {
        var url = string.Format(CultureInfo.InvariantCulture, XueqiuMinuteUrl, Uri.EscapeDataString(info.QuoteSymbol));
        using var document = await GetXueqiuJsonAsync(url, ct);
        return ParseXueqiuMinute(info.Id, document.RootElement);
    }

    private async Task<DividendQuote?> GetCnbcQuoteAsync(DividendIndexInfo info, CancellationToken ct)
    {
        var url = string.Format(CultureInfo.InvariantCulture, CnbcQuoteUrl, Uri.EscapeDataString(info.QuoteSymbol));
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Referrer = new Uri("https://www.cnbc.com/quotes/" + info.QuoteSymbol);
        request.Headers.Accept.ParseAdd("application/json, text/plain, */*");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        return ParseCnbcQuote(info.Id, document.RootElement);
    }

    private async Task<JsonDocument> GetXueqiuJsonAsync(string url, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 2; attempt++)
        {
            await EnsureXueqiuSessionAsync(ct);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Referrer = new Uri("https://xueqiu.com/");
            request.Headers.Accept.ParseAdd("application/json, text/plain, */*");
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized || (int)response.StatusCode == 400)
            {
                _xueqiuSessionReady = false;
                continue;
            }
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (HasXueqiuError(document.RootElement))
            {
                document.Dispose();
                _xueqiuSessionReady = false;
                if (attempt == 0) continue;
                throw new InvalidOperationException("雪球行情接口返回错误。");
            }
            return document;
        }
        throw new InvalidOperationException("雪球行情接口会话初始化失败。");
    }

    private async Task EnsureXueqiuSessionAsync(CancellationToken ct)
    {
        if (_xueqiuSessionReady) return;
        await _authGate.WaitAsync(ct);
        try
        {
            if (_xueqiuSessionReady) return;
            using var request = new HttpRequestMessage(HttpMethod.Get, XueqiuHomeUrl);
            request.Headers.Referrer = new Uri("https://xueqiu.com/");
            request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();
            _xueqiuSessionReady = true;
        }
        finally
        {
            _authGate.Release();
        }
    }

    private static bool HasXueqiuError(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) return true;
        if (!root.TryGetProperty("error_code", out var code)) return false;
        return code.ValueKind switch
        {
            JsonValueKind.Number => code.TryGetInt32(out var value) && value != 0,
            JsonValueKind.String => !string.IsNullOrEmpty(code.GetString()) && code.GetString() != "0",
            _ => false,
        };
    }

    /// <summary>
    /// Parse a Xueqiu quote payload: data.quote.{current,last_close,percent,timestamp}.
    /// Returns null when the payload has no usable quote for the symbol.
    /// </summary>
    public static DividendQuote? ParseXueqiuQuote(string indexId, JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) return null;
        if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object) return null;
        if (!data.TryGetProperty("quote", out var quote) || quote.ValueKind != JsonValueKind.Object) return null;
        if (!TryGetNumber(quote, "current", out var current) || current <= 0) return null;
        if (!TryGetNumber(quote, "last_close", out var prevClose) || prevClose <= 0) return null;
        if (!TryGetNumber(quote, "timestamp", out var timestamp) || timestamp <= 0) return null;
        var pct = TryGetNumber(quote, "percent", out var percent)
            ? percent
            : (current / prevClose - 1) * 100;
        var time = FromUnixMilliseconds((long)timestamp);
        return new DividendQuote(indexId, current, prevClose, pct, time, "雪球行情");
    }

    /// <summary>
    /// Parse a Xueqiu minute payload: data.{last_close, items[].{timestamp,current}}.
    /// Items are sorted, de-duplicated by minute and stamped in Beijing time.
    /// </summary>
    public static DividendIntradaySeries? ParseXueqiuMinute(string indexId, JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) return null;
        if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object) return null;
        if (!TryGetNumber(data, "last_close", out var prevClose) || prevClose <= 0) return null;
        if (!data.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array) return null;
        var points = new List<DividendIntradayPoint>();
        foreach (var item in items.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            if (!TryGetNumber(item, "timestamp", out var timestamp) || timestamp <= 0) continue;
            if (!TryGetNumber(item, "current", out var current) || current <= 0) continue;
            var time = FromUnixMilliseconds((long)timestamp);
            points.Add(new DividendIntradayPoint(time, current));
        }
        if (points.Count == 0) return null;
        var normalized = points
            .GroupBy(x => new DateTime(x.Time.Year, x.Time.Month, x.Time.Day, x.Time.Hour, x.Time.Minute, 0))
            .Select(g => g.OrderBy(x => x.Time).Last())
            .OrderBy(x => x.Time)
            .ToList();
        return new DividendIntradaySeries(indexId, prevClose, normalized);
    }

    /// <summary>
    /// Parse a Xueqiu daily kline payload: data.column names the fields and
    /// data.item rows hold [timestamp, ..., close, ...] values. Only rows inside
    /// [start, end] with a positive close are kept, ascending and de-duplicated by
    /// date; timestamps are shifted to Beijing time before taking the date.
    /// </summary>
    public static List<DividendIndexPoint> ParseXueqiuKline(JsonElement root, DateTime start, DateTime end)
    {
        var result = new List<DividendIndexPoint>();
        if (root.ValueKind != JsonValueKind.Object) return result;
        if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object) return result;
        if (!data.TryGetProperty("item", out var items) || items.ValueKind != JsonValueKind.Array) return result;
        var closeIndex = 5;
        if (data.TryGetProperty("column", out var column) && column.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var name in column.EnumerateArray())
            {
                if (name.ValueKind == JsonValueKind.String && name.GetString() == "close")
                {
                    closeIndex = index;
                    break;
                }
                index++;
            }
        }
        foreach (var row in items.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() <= closeIndex) continue;
            if (row[0].ValueKind != JsonValueKind.Number || !row[0].TryGetInt64(out var timestamp) || timestamp <= 0) continue;
            var element = row[closeIndex];
            double close;
            if (element.ValueKind == JsonValueKind.Number)
            {
                if (!element.TryGetDouble(out close)) continue;
            }
            else if (element.ValueKind == JsonValueKind.String)
            {
                if (!double.TryParse((element.GetString() ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out close)) continue;
            }
            else continue;
            if (close <= 0) continue;
            var date = FromUnixMilliseconds(timestamp).Date;
            if (date < start.Date || date > end.Date) continue;
            result.Add(new DividendIndexPoint(date, close));
        }
        return result
            .GroupBy(x => x.Date)
            .Select(g => g.Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    /// <summary>
    /// Parse a CNBC restQuote payload: FormattedQuoteResult.FormattedQuote[]. The
    /// fields last, change_pct and previous_day_closing are comma-grouped strings.
    /// </summary>
    public static DividendQuote? ParseCnbcQuote(string indexId, JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) return null;
        if (!root.TryGetProperty("FormattedQuoteResult", out var result) || result.ValueKind != JsonValueKind.Object)
            return null;
        if (!result.TryGetProperty("FormattedQuote", out var quotes) || quotes.ValueKind != JsonValueKind.Array)
            return null;
        foreach (var item in quotes.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            if (!TryGetNumber(item, "last", out var last) || last <= 0) continue;
            if (!TryGetNumber(item, "previous_day_closing", out var prevClose) || prevClose <= 0) continue;
            if (!TryReadCnbcTime(item, out var time)) continue;
            var pct = TryGetNumber(item, "change_pct", out var percent)
                ? percent
                : (last / prevClose - 1) * 100;
            return new DividendQuote(indexId, last, prevClose, pct, time, "CNBC 行情");
        }
        return null;
    }

    private static bool TryReadCnbcTime(JsonElement item, out DateTime beijing)
    {
        beijing = default;
        if (!item.TryGetProperty("last_time", out var timeElement) || timeElement.ValueKind != JsonValueKind.String)
            return false;
        var raw = (timeElement.GetString() ?? "").Trim();
        if (raw.Length == 0) return false;
        // CNBC emits offsets without a colon ("-0500"); normalise to "-05:00".
        if (raw.Length >= 5)
        {
            var sign = raw.Length - 5;
            if ((raw[sign] == '+' || raw[sign] == '-')
                && char.IsDigit(raw[^4]) && char.IsDigit(raw[^3])
                && char.IsDigit(raw[^2]) && char.IsDigit(raw[^1]))
                raw = raw[..^2] + ":" + raw[^2..];
        }
        if (!DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var offset))
            return false;
        beijing = offset.ToOffset(BeijingOffset).DateTime;
        return true;
    }

    private static DateTime FromUnixMilliseconds(long milliseconds) =>
        DateTimeOffset.FromUnixTimeMilliseconds(milliseconds).ToOffset(BeijingOffset).DateTime;

    private static bool TryGetNumber(JsonElement obj, string name, out double value)
    {
        value = 0;
        if (!obj.TryGetProperty(name, out var element)) return false;
        switch (element.ValueKind)
        {
            case JsonValueKind.Number:
                return element.TryGetDouble(out value);
            case JsonValueKind.String:
                var raw = (element.GetString() ?? "").Trim().TrimEnd('%').Replace(",", "");
                return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
            default:
                return false;
        }
    }
}
