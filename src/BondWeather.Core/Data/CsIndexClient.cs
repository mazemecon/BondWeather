using System.Globalization;
using System.Text.Json;
using BondWeather.Core.Models;

namespace BondWeather.Core.Data;

/// <summary>
/// China Securities Index (中证指数有限公司) official daily index data endpoint.
/// The CSI 300 ("000300") daily record publishes close and price-to-earnings
/// ratio ("peg"), which the valuation page uses for its earnings-yield series.
/// The same endpoint also serves the daily closes of the CSI dividend indices
/// (e.g. H30269 / 931446 / 930955 / 932422) shown on the dividend page.
/// </summary>
public sealed class CsIndexClient
{
    private const string PerfUrl = "https://www.csindex.com.cn/csindex-home/perf/index-perf";
    private const string PeHistoryUrl = "https://www.csindex.com.cn/csindex-home/perf/indexCsiDsPe";
    private const string Csi300Code = "000300";

    // The CSI endpoint applies WAF rate limiting when a client fires many requests in
    // a burst (it starts answering 403). All callers therefore share one gentle gate:
    // at most two requests in flight, started at least MinRequestSpacingMs apart, with
    // one retry after a short pause when a request is throttled or fails transiently.
    private static readonly SemaphoreSlim RequestGate = new(2, 2);
    private static readonly SemaphoreSlim PaceLock = new(1, 1);
    private const int MinRequestSpacingMs = 400;
    private const int MaxAttempts = 2;
    private static DateTime _lastRequestStartedUtc = DateTime.MinValue;

    private readonly HttpClient _http;

    public CsIndexClient(HttpClient http) => _http = http;

    /// <summary>
    /// Fetch daily CSI 300 close and PE from startDate to endDate. Queries are split
    /// into two-year windows (bounded concurrency) to keep each response small.
    /// </summary>
    public async Task<IReadOnlyList<EquityValuationPoint>> GetCsi300ValuationAsync(
        DateTime startDate, DateTime endDate, CancellationToken ct = default)
    {
        return await GetIndexPerfAsync(Csi300Code, startDate, endDate, ct);
    }

    /// <summary>
    /// Fetch daily closes for any CSI index code (e.g. "H30269") from startDate to
    /// endDate. The dividend page asks for a single ~3-year window, which fits in one
    /// request; keeping it to one request per index avoids triggering the endpoint's
    /// rate limit.
    /// </summary>
    public async Task<IReadOnlyList<DividendIndexPoint>> GetIndexHistoryAsync(
        string indexCode, DateTime startDate, DateTime endDate, CancellationToken ct = default)
    {
        var start = startDate.Date;
        var end = endDate.Date;
        if (end < start) return [];
        var perf = await FetchRangeAsync(indexCode, start, end, ct);
        return perf
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .Select(x => new DividendIndexPoint(x.Date, x.Close))
            .ToList();
    }

    /// <summary>
    /// Fetch the official daily PE history of a CSI index (indexCsiDsPe, full history
    /// published by CSI in one response). Used by the dividend valuation section for
    /// PE, the valuation percentile and the equity-bond spread.
    /// </summary>
    public async Task<IReadOnlyList<DividendPePoint>> GetIndexPeHistoryAsync(
        string indexCode, CancellationToken ct = default)
    {
        var url = $"{PeHistoryUrl}?indexCode={Uri.EscapeDataString(indexCode)}";
        return await FetchWithGateAsync(url, ParseIndexPeHistory, ct);
    }

    private async Task<IReadOnlyList<EquityValuationPoint>> GetIndexPerfAsync(
        string indexCode, DateTime startDate, DateTime endDate, CancellationToken ct)
    {
        var start = startDate.Date;
        var end = endDate.Date;
        if (end < start) return [];
        var chunks = new List<(DateTime Start, DateTime End)>();
        for (var cursor = start; cursor <= end;)
        {
            var chunkEnd = cursor.AddYears(2).AddDays(-1);
            if (chunkEnd > end) chunkEnd = end;
            chunks.Add((cursor, chunkEnd));
            cursor = chunkEnd.AddDays(1);
        }

        var tasks = chunks.Select(chunk => FetchRangeAsync(indexCode, chunk.Start, chunk.End, ct));
        var results = await Task.WhenAll(tasks);
        return results
            .SelectMany(x => x)
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    private async Task<List<EquityValuationPoint>> FetchRangeAsync(
        string indexCode, DateTime start, DateTime end, CancellationToken ct)
    {
        var url = $"{PerfUrl}?indexCode={Uri.EscapeDataString(indexCode)}&startDate={start:yyyyMMdd}&endDate={end:yyyyMMdd}";
        return await FetchWithGateAsync(url, ParseIndexPerf, ct);
    }

    /// <summary>GET a CSI JSON endpoint through the shared rate-limit gate and parse it.</summary>
    private async Task<T> FetchWithGateAsync<T>(string url, Func<JsonElement, T> parse, CancellationToken ct)
    {
        Exception? lastError = null;
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            if (attempt > 1) await Task.Delay(1200, ct);
            await RequestGate.WaitAsync(ct);
            try
            {
                await PaceAsync(ct);
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Referrer = new Uri("https://www.csindex.com.cn/");
                request.Headers.Accept.ParseAdd("application/json, text/plain, */*");
                using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
                if ((int)response.StatusCode is 403 or 429 || (int)response.StatusCode >= 500)
                    throw new HttpRequestException(
                        $"中证指数接口暂时限制了访问（HTTP {(int)response.StatusCode}）。", null, response.StatusCode);
                response.EnsureSuccessStatusCode();
                await using var stream = await response.Content.ReadAsStreamAsync(ct);
                using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
                return parse(document.RootElement);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && ct.IsCancellationRequested))
            {
                lastError = ex;
                // A 403 from the CSI WAF is a block page, not a hiccup: retrying at once
                // only adds load, so give up on this range and let the caller fall back.
                if (ex is HttpRequestException { StatusCode: System.Net.HttpStatusCode.Forbidden }) break;
            }
            finally
            {
                RequestGate.Release();
            }
        }
        throw lastError ?? new InvalidOperationException("中证指数接口请求失败。");
    }

    /// <summary>Space out request starts so the endpoint never sees a burst from this client.</summary>
    private static async Task PaceAsync(CancellationToken ct)
    {
        await PaceLock.WaitAsync(ct);
        try
        {
            var waitMs = MinRequestSpacingMs - (DateTime.UtcNow - _lastRequestStartedUtc).TotalMilliseconds;
            if (waitMs > 0) await Task.Delay((int)Math.Ceiling(waitMs), ct);
            _lastRequestStartedUtc = DateTime.UtcNow;
        }
        finally
        {
            PaceLock.Release();
        }
    }

    /// <summary>Parse an index-perf JSON payload into dated close / PE points (invalid PE kept as null).</summary>
    public static List<EquityValuationPoint> ParseIndexPerf(JsonElement root)
    {
        var result = new List<EquityValuationPoint>();
        if (root.ValueKind != JsonValueKind.Object) return result;
        if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array) return result;
        foreach (var item in data.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            if (!item.TryGetProperty("tradeDate", out var dateElement) || dateElement.ValueKind != JsonValueKind.String)
                continue;
            if (!DateTime.TryParseExact(dateElement.GetString(), "yyyyMMdd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date)) continue;
            if (!item.TryGetProperty("close", out var closeElement) || closeElement.ValueKind != JsonValueKind.Number ||
                !closeElement.TryGetDouble(out var close) || close <= 0 || close > 1_000_000) continue;
            double? pe = null;
            if (item.TryGetProperty("peg", out var peElement) && peElement.ValueKind == JsonValueKind.Number &&
                peElement.TryGetDouble(out var peValue) && peValue > 0 && peValue < 1000)
                pe = peValue;
            result.Add(new EquityValuationPoint(date, close, pe));
        }
        return result.OrderBy(x => x.Date).ToList();
    }

    /// <summary>
    /// Parse an indexCsiDsPe payload (data[].{tradeDate, peg}) into ascending PE points.
    /// Invalid or non-positive PE values are skipped.
    /// </summary>
    public static List<DividendPePoint> ParseIndexPeHistory(JsonElement root)
    {
        var result = new List<DividendPePoint>();
        if (root.ValueKind != JsonValueKind.Object) return result;
        if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array) return result;
        foreach (var item in data.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            if (!item.TryGetProperty("tradeDate", out var dateElement) || dateElement.ValueKind != JsonValueKind.String)
                continue;
            if (!DateTime.TryParseExact(dateElement.GetString(), "yyyyMMdd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date)) continue;
            if (!item.TryGetProperty("peg", out var peElement) || peElement.ValueKind != JsonValueKind.Number ||
                !peElement.TryGetDouble(out var pe) || pe <= 0 || pe >= 1000) continue;
            result.Add(new DividendPePoint(date, pe));
        }
        return result
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }
}
