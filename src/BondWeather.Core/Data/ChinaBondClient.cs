using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using BondWeather.Core.Analytics;
using BondWeather.Core.Models;

namespace BondWeather.Core.Data;

/// <summary>
/// Official CCDC index endpoint used by yield.chinabond.com.cn. The selected
/// series is the wealth (total-return) variant with all maturities ("00").
/// </summary>
public sealed class ChinaBondClient
{
    private const string BaseUrl =
        "https://yield.chinabond.com.cn/cbweb-mn/indices/singleIndexQueryResult";
    private const string YieldCurveUrl =
        "https://yield.chinabond.com.cn/cbweb-mn/yc/searchYc";
    private const string YieldHistoryUrl =
        "https://yield.chinabond.com.cn/cbweb-pbc-web/pbc/historyQuery";
    private static readonly IReadOnlyDictionary<string, string> YieldCurveIds =
        new Dictionary<string, string>
        {
            [YieldCurveKeys.Treasury] = "2c9081e50a2f9606010a3068cae70001",
            [YieldCurveKeys.Cdb] = "8a8b2ca037a7ca910137bfaa94fa5057",
            [YieldCurveKeys.MtnAaa] = "2c9081880fa9d507010fb8505b393fe7",
            [YieldCurveKeys.Ncd] = "8308218D1D030E0DE0540010E03EE6DA",
        };

    // Curve ids accepted by the pbc/historyQuery page ("qxId" query parameter).
    private static readonly IReadOnlyDictionary<string, string> HistoryCurveIds =
        new Dictionary<string, string>
        {
            [YieldCurveKeys.Treasury] = "hzsylqx",
            [YieldCurveKeys.MtnAaa] = "zdqpjsylqx",
        };

    private readonly HttpClient _http;

    public ChinaBondClient(HttpClient http) => _http = http;

    /// <summary>
    /// Fetch daily yields (percent) for one curve and tenor from the ChinaBond
    /// history page. Curve keys are <see cref="YieldCurveKeys.Treasury"/> (中债国债收益率曲线)
    /// and <see cref="YieldCurveKeys.MtnAaa"/> (中债中短期票据收益率曲线 AAA); supported tenors
    /// are 0.25, 0.5, 1, 3, 5, 7, 10 and 30 years. The page accepts at most about one
    /// year per query, so the range is requested in annual chunks.
    /// </summary>
    public async Task<IReadOnlyList<CurveYieldPoint>> GetYieldHistoryAsync(
        string curveKey, double tenorYears, DateTime startDate, DateTime endDate, CancellationToken ct = default)
    {
        if (!HistoryCurveIds.TryGetValue(curveKey, out var curveId))
            throw new ArgumentException($"Unknown yield curve: {curveKey}", nameof(curveKey));
        var start = startDate.Date;
        var end = endDate.Date;
        if (end < start) return [];
        var chunks = new List<(DateTime Start, DateTime End)>();
        for (var cursor = start; cursor <= end;)
        {
            var chunkEnd = cursor.AddYears(1).AddDays(-1);
            if (chunkEnd > end) chunkEnd = end;
            chunks.Add((cursor, chunkEnd));
            cursor = chunkEnd.AddDays(1);
        }

        // Parallel annual chunks (the endpoint is latency-bound at a few seconds per
        // request): four at a time per series keeps the total burst modest across the
        // three curve series the valuation page requests together.
        using var gate = new SemaphoreSlim(4, 4);
        var tasks = chunks.Select(async chunk =>
        {
            await gate.WaitAsync(ct);
            try
            {
                return await FetchYieldHistoryChunkAsync(curveId, tenorYears, chunk.Start, chunk.End, ct);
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

    private async Task<List<CurveYieldPoint>> FetchYieldHistoryChunkAsync(
        string curveId, double tenorYears, DateTime start, DateTime end, CancellationToken ct)
    {
        var tenor = tenorYears.ToString("0.##", CultureInfo.InvariantCulture);
        var url = $"{YieldHistoryUrl}?startDate={start:yyyy-MM-dd}&endDate={end:yyyy-MM-dd}&gjqx={tenor}&qxId={curveId}&locale=zh_CN";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Referrer = new Uri("https://yield.chinabond.com.cn/cbweb-pbc-web/pbc/historyQuery?locale=zh_CN");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync(ct);
        return ParseYieldHistoryHtml(html);
    }

    /// <summary>
    /// Parse a ChinaBond history table where one tenor column is filled per row
    /// (columns: curve name, date, 3M, 6M, 1Y, 3Y, 5Y, 7Y, 10Y, 30Y).
    /// </summary>
    public static List<CurveYieldPoint> ParseYieldHistoryHtml(string html)
    {
        var points = new List<CurveYieldPoint>();
        if (string.IsNullOrEmpty(html)) return points;
        foreach (Match row in Regex.Matches(html, @"<tr[\s\S]*?</tr>", RegexOptions.IgnoreCase))
        {
            var cells = Regex.Matches(row.Value, @"<td[^>]*>([\s\S]*?)</td>", RegexOptions.IgnoreCase);
            if (cells.Count < 3) continue;
            var dateText = Regex.Replace(cells[1].Groups[1].Value, "<[^>]+>", "").Trim();
            if (!DateTime.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date)) continue;
            double? yieldPct = null;
            for (var i = 2; i < cells.Count && i <= 9; i++)
            {
                var text = Regex.Replace(cells[i].Groups[1].Value, "<[^>]+>", "").Trim();
                if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) &&
                    value > 0 && value <= 30)
                {
                    yieldPct = value;
                    break;
                }
            }
            if (yieldPct is null) continue;
            points.Add(new CurveYieldPoint(date, yieldPct.Value));
        }
        return points.OrderBy(x => x.Date).ToList();
    }

    /// <summary>
    /// Fetch the official ChinaBond 10-year government yield history from 2006-03-01
    /// to endDate. The history page accepts at most about one year per query, so the
    /// range is requested in annual chunks (with a small concurrency limit).
    /// </summary>
    public async Task<IReadOnlyList<GovernmentYieldPoint>> GetTenYearTreasuryYieldAsync(
        DateTime startDate, DateTime endDate, CancellationToken ct = default)
    {
        var start = startDate.Date < new DateTime(2006, 3, 1) ? new DateTime(2006, 3, 1) : startDate.Date;
        var end = endDate.Date;
        if (end < start) return [];
        var chunks = new List<(DateTime Start, DateTime End)>();
        for (var cursor = start; cursor <= end;)
        {
            var chunkEnd = cursor.AddYears(1).AddDays(-1);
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
                return await FetchTenYearYieldChunkAsync(chunk.Start, chunk.End, ct);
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
            .Select(g => g.Last())
            .OrderBy(x => x.Date)
            .ToList();
    }

    private async Task<List<GovernmentYieldPoint>> FetchTenYearYieldChunkAsync(
        DateTime start, DateTime end, CancellationToken ct)
    {
        var url = $"{YieldHistoryUrl}?endDate={end:yyyy-MM-dd}&gjqx=10&&locale=zh_CN&qxId=hzsylqx&startDate={start:yyyy-MM-dd}";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Referrer = new Uri("https://yield.chinabond.com.cn/cbweb-pbc-web/pbc/historyQuery?locale=zh_CN");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync(ct);
        return ParseTenYearYieldHistory(html);
    }

    /// <summary>Parse the 10Y treasury table returned by the ChinaBond history page.</summary>
    public static List<GovernmentYieldPoint> ParseTenYearYieldHistory(string html)
    {
        return ParseYieldHistoryHtml(html)
            .Select(x => new GovernmentYieldPoint(x.Date, x.YieldPct))
            .ToList();
    }

    /// <summary>
    /// Fetch official daily shifts for the treasury, CDB, MTN AAA and NCD curves.
    /// Returns null when the as-of date has not been published yet (e.g. intraday),
    /// in which case the caller falls back to the live bond-level change measure.
    /// </summary>
    public async Task<YieldCurveShiftSet?> GetYieldCurveShiftsAsync(DateTime asOfDate, CancellationToken ct = default)
    {
        var asOf = asOfDate.Date;
        var current = await FetchAllYieldCurvesAsync(asOf, ct);
        if (current is null) return null;

        DateTime? previousDate = null;
        Dictionary<string, List<CurvePoint>>? previous = null;
        for (var days = 1; days <= 10; days++)
        {
            var candidate = asOf.AddDays(-days);
            var fetched = await FetchAllYieldCurvesAsync(candidate, ct);
            if (fetched is null) continue;
            previousDate = candidate;
            previous = fetched;
            break;
        }
        if (previous is null || previousDate is null) return null;

        var shifts = new Dictionary<string, List<YieldCurvePoint>>();
        foreach (var key in YieldCurveIds.Keys)
        {
            var now = current[key];
            var then = previous[key];
            var byYears = then.ToDictionary(p => p.Years, p => p.YieldPct);
            var list = new List<YieldCurvePoint>();
            foreach (var point in now)
            {
                if (!byYears.TryGetValue(point.Years, out var oldYield)) continue;
                list.Add(new YieldCurvePoint(point.Years, (point.YieldPct - oldYield) * 100.0));
            }
            if (list.Count < 2) return null;
            shifts[key] = list.OrderBy(x => x.Years).ToList();
        }
        return new YieldCurveShiftSet
        {
            AsOfDate = asOf,
            PreviousDate = previousDate.Value,
            Curves = shifts,
        };
    }

    private async Task<Dictionary<string, List<CurvePoint>>?> FetchAllYieldCurvesAsync(DateTime date, CancellationToken ct)
    {
        var tasks = YieldCurveIds.Select(async pair =>
            (pair.Key, Points: await FetchYieldCurvePointsAsync(pair.Value, date, ct)));
        var results = await Task.WhenAll(tasks);
        var dict = new Dictionary<string, List<CurvePoint>>();
        foreach (var (key, points) in results)
        {
            if (points.Count < 2) return null;
            dict[key] = points;
        }
        return dict;
    }

    private async Task<List<CurvePoint>> FetchYieldCurvePointsAsync(string curveId, DateTime date, CancellationToken ct)
    {
        var day = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var url = $"{YieldCurveUrl}?xyzSelect=txy&&workTimes={day},,,,,&&dxbj=0&&qxll=0,&&yqqxN=N&&yqqxK=K&&ycDefIds={curveId}&&locale=zh_CN";
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent("", Encoding.UTF8, "application/x-www-form-urlencoded"),
        };
        request.Headers.Referrer = new Uri("https://yield.chinabond.com.cn/cbweb-mn/yield_main?locale=zh_CN");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        return ParseCurvePoints(document.RootElement);
    }

    /// <summary>
    /// Fetch the last <paramref name="calendarDays"/> days of curve-derived weather for
    /// the three categories shown on the market page. Each day's weather uses the same
    /// up-share thresholds as the live market weather, computed across curve tenors
    /// instead of individual bonds.
    /// </summary>
    public async Task<IReadOnlyDictionary<BondGroup, IReadOnlyList<CurveWeatherDay>>> GetCurveWeatherHistoryAsync(
        DateTime endDate, int calendarDays = 30, CancellationToken ct = default)
    {
        return await GetCurveWeatherRangeAsync(endDate.Date.AddDays(-(calendarDays - 1)), endDate, ct);
    }

    /// <summary>
    /// Curve-derived weather for an arbitrary date range (used for calendar-month
    /// popups; previous trading day data is fetched automatically for the first day).
    /// </summary>
    public async Task<IReadOnlyDictionary<BondGroup, IReadOnlyList<CurveWeatherDay>>> GetCurveWeatherRangeAsync(
        DateTime startDate, DateTime endDate, CancellationToken ct = default)
    {
        var start = startDate.Date;
        var end = endDate.Date;
        if (end < start)
            return new Dictionary<BondGroup, IReadOnlyList<CurveWeatherDay>>();
        var fetchStart = start.AddDays(-12);
        var groups = new (BondGroup Group, string Key)[]
        {
            (BondGroup.Rates, YieldCurveKeys.Cdb),
            (BondGroup.Credit, YieldCurveKeys.MtnAaa),
            (BondGroup.NegotiableCd, YieldCurveKeys.Ncd),
        };
        var tasks = groups.Select(async pair =>
            (pair.Group, Days: await BuildCurveWeatherAsync(pair.Key, fetchStart, start, end, ct)));
        var results = await Task.WhenAll(tasks);
        return results.ToDictionary(x => x.Group, x => x.Days);
    }

    private async Task<IReadOnlyList<CurveWeatherDay>> BuildCurveWeatherAsync(
        string curveKey, DateTime fetchStart, DateTime start, DateTime end, CancellationToken ct)
    {
        var history = await FetchCurveHistoryAsync(curveKey, fetchStart, end, ct);
        var ordered = history.OrderBy(x => x.Key).ToList();
        var days = new List<CurveWeatherDay>();
        for (var day = start; day <= end; day = day.AddDays(1))
        {
            if (!history.TryGetValue(day, out var now) || now.Count == 0)
            {
                days.Add(new CurveWeatherDay(day, false, WeatherKind.Unknown, null, 0, 0));
                continue;
            }
            var previousEntry = ordered.LastOrDefault(x => x.Key < day);
            if (previousEntry.Value is null)
            {
                days.Add(new CurveWeatherDay(day, false, WeatherKind.Unknown, null, 0, 0));
                continue;
            }
            var previous = previousEntry.Value.ToDictionary(x => x.Years, x => x.YieldPct);
            var up = 0;
            var down = 0;
            foreach (var point in now)
            {
                if (!previous.TryGetValue(point.Years, out var old)) continue;
                if (point.YieldPct < old - 1e-9) up++;
                else if (point.YieldPct > old + 1e-9) down++;
            }
            var valid = up + down;
            var weather = valid == 0 ? WeatherKind.Unknown : MarketAnalyzer.WeatherFromShare((double)up / valid, valid);
            days.Add(new CurveWeatherDay(day, true, weather, valid > 0 ? (double)up / valid : null, up, down));
        }
        return days;
    }

    // The searchYc endpoint resets connections when hit with a large burst (monthly
    // calendars request several chunks x three curves at once), so cap concurrency
    // and retry a transient network failure once.
    private static readonly SemaphoreSlim CurveHistoryGate = new(4, 4);

    private async Task<Dictionary<DateTime, List<CurvePoint>>> FetchCurveHistoryAsync(
        string curveKey, DateTime from, DateTime to, CancellationToken ct)
    {
        if (!YieldCurveIds.TryGetValue(curveKey, out var curveId))
            throw new ArgumentException($"Unknown yield curve: {curveKey}", nameof(curveKey));
        var dates = Enumerable.Range(0, Math.Max(0, (to.Date - from.Date).Days + 1))
            .Select(i => from.Date.AddDays(i))
            .Where(d => d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            .ToList();
        var chunks = dates.Chunk(6).ToList();
        var tasks = chunks.Select(async chunk =>
        {
            await CurveHistoryGate.WaitAsync(ct);
            try
            {
                return await FetchCurveHistoryChunkAsync(curveId, chunk, ct);
            }
            finally
            {
                CurveHistoryGate.Release();
            }
        });
        var results = await Task.WhenAll(tasks);
        var history = new Dictionary<DateTime, List<CurvePoint>>();
        foreach (var batch in results)
            foreach (var item in batch)
                history[item.Date] = item.Points.ToList();
        return history;
    }

    private async Task<List<CurveHistoryPoint>> FetchCurveHistoryChunkAsync(
        string curveId, DateTime[] chunk, CancellationToken ct)
    {
        var times = string.Join(",", chunk.Select(d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        times += new string(',', 6 - chunk.Length);
        var url = $"{YieldCurveUrl}?xyzSelect=txy&&workTimes={times}&&dxbj=0&&qxll=0,&&yqqxN=N&&yqqxK=K&&ycDefIds={curveId}&&locale=zh_CN";
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent("", Encoding.UTF8, "application/x-www-form-urlencoded"),
                };
                request.Headers.Referrer = new Uri("https://yield.chinabond.com.cn/cbweb-mn/yield_main?locale=zh_CN");
                using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
                response.EnsureSuccessStatusCode();
                await using var stream = await response.Content.ReadAsStreamAsync(ct);
                using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
                return ParseCurveHistory(document.RootElement);
            }
            catch (Exception ex) when (attempt == 0 && !ct.IsCancellationRequested &&
                                       ex is HttpRequestException or IOException or TaskCanceledException)
            {
                await Task.Delay(350, ct);
            }
        }
    }

    /// <summary>Parse a multi-date searchYc response into date + curve points.</summary>
    public static List<CurveHistoryPoint> ParseCurveHistory(JsonElement root)
    {
        var result = new List<CurveHistoryPoint>();
        if (root.ValueKind != JsonValueKind.Array) return result;
        foreach (var item in root.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            if (!item.TryGetProperty("worktime", out var workTime) || workTime.ValueKind != JsonValueKind.String) continue;
            if (!DateTime.TryParseExact(workTime.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date)) continue;
            if (!item.TryGetProperty("seriesData", out var series)) continue;
            result.Add(new CurveHistoryPoint(date, ParseSeriesData(series)));
        }
        return result.OrderBy(x => x.Date).ToList();
    }

    /// <summary>Parse a searchYc response into (tenor years, yield percent) points.</summary>
    public static List<CurvePoint> ParseCurvePoints(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() == 0) return [];
        var first = root[0];
        if (first.ValueKind != JsonValueKind.Object ||
            !first.TryGetProperty("seriesData", out var series) ||
            series.ValueKind != JsonValueKind.Array)
            return [];
        return ParseSeriesData(series);
    }

    private static List<CurvePoint> ParseSeriesData(JsonElement series)
    {
        var result = new List<CurvePoint>();
        if (series.ValueKind != JsonValueKind.Array) return result;
        foreach (var item in series.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Array || item.GetArrayLength() < 2) continue;
            if (!item[0].TryGetDouble(out var years) || !item[1].TryGetDouble(out var yieldPct)) continue;
            if (years < 0 || yieldPct <= 0 || yieldPct > 30) continue;
            result.Add(new CurvePoint(years, yieldPct));
        }
        return result.OrderBy(x => x.Years).ToList();
    }

    public async Task<IndexSeries> GetHistoryAsync(BenchmarkInfo benchmark, CancellationToken ct = default)
    {
        var url = $"{BaseUrl}?indexid={benchmark.SourceId}&&qxlxt=00&&ltcslx=&&zslxt=CFZS&zslxt1=CFZS&&lx=1&&locale=zh_CN";
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent("", Encoding.UTF8, "application/x-www-form-urlencoded"),
        };
        request.Headers.Referrer = new Uri("https://yield.chinabond.com.cn/cbweb-mn/indices/single_index_query?locale=zh_CN");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        var points = ParseSeries(document.RootElement);
        if (points.Count < 2)
            throw new InvalidOperationException("中债指数接口没有返回足够的历史数据。");
        return new IndexSeries
        {
            BenchmarkId = benchmark.Id,
            DisplayName = benchmark.Name,
            SourceId = benchmark.SourceId,
            Points = points,
            FetchedAt = BeijingClock.Now,
            IsFromCache = false,
        };
    }

    public static IReadOnlyList<IndexPoint> ParseSeries(JsonElement root, string seriesKey = "CFZS_00")
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(seriesKey, out var series) ||
            series.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException("中债指数返回结构已变化，未找到财富指数序列。");

        var byDate = new Dictionary<DateTime, double>();
        foreach (var property in series.EnumerateObject())
        {
            if (!long.TryParse(property.Name, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ms))
                continue;
            if (property.Value.ValueKind != JsonValueKind.Number ||
                !property.Value.TryGetDouble(out var close) || close <= 0)
                continue;
            var date = BeijingClock.FromUnixMilliseconds(ms).Date;
            byDate[date] = close;
        }
        return byDate.OrderBy(x => x.Key).Select(x => new IndexPoint(x.Key, x.Value)).ToList();
    }
}

public sealed record CurvePoint(double Years, double YieldPct);
public sealed record CurveHistoryPoint(DateTime Date, IReadOnlyList<CurvePoint> Points);
