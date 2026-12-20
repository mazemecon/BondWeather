using System.Globalization;
using System.Text.Json;
using BondWeather.Core.Models;

namespace BondWeather.Core.Data;

/// <summary>
/// China Securities Index (中证指数有限公司) official daily index data endpoint.
/// The CSI 300 ("000300") daily record publishes close and price-to-earnings
/// ratio ("peg"), which the valuation page uses for its earnings-yield series.
/// </summary>
public sealed class CsIndexClient
{
    private const string PerfUrl = "https://www.csindex.com.cn/csindex-home/perf/index-perf";
    private const string Csi300Code = "000300";

    private readonly HttpClient _http;

    public CsIndexClient(HttpClient http) => _http = http;

    /// <summary>
    /// Fetch daily CSI 300 close and PE from startDate to endDate. Queries are split
    /// into two-year windows (bounded concurrency) to keep each response small.
    /// </summary>
    public async Task<IReadOnlyList<EquityValuationPoint>> GetCsi300ValuationAsync(
        DateTime startDate, DateTime endDate, CancellationToken ct = default)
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

        using var gate = new SemaphoreSlim(4, 4);
        var tasks = chunks.Select(async chunk =>
        {
            await gate.WaitAsync(ct);
            try
            {
                return await FetchChunkAsync(chunk.Start, chunk.End, ct);
            }
            finally
            {
                gate.Release();
            }
        });
        var results = await Task.WhenAll(tasks);
        return results
            .SelectMany(x => x)
            .GroupBy(x => x.Date.Date)
            .Select(g => g.OrderBy(x => x.Date).Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    private async Task<List<EquityValuationPoint>> FetchChunkAsync(DateTime start, DateTime end, CancellationToken ct)
    {
        var url = $"{PerfUrl}?indexCode={Csi300Code}&startDate={start:yyyyMMdd}&endDate={end:yyyyMMdd}";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Referrer = new Uri("https://www.csindex.com.cn/");
        request.Headers.Accept.ParseAdd("application/json, text/plain, */*");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        return ParseIndexPerf(document.RootElement);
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
}
