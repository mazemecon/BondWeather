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
