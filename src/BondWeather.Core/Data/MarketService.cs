using System.Collections.Concurrent;
using BondWeather.Core.Analytics;
using BondWeather.Core.Models;

namespace BondWeather.Core.Data;

public sealed class MarketService
{
    private readonly ChinaMoneyClient _client;
    private readonly BondMetadataStore _metadata;

    public MarketService(ChinaMoneyClient client, BondMetadataStore metadata)
    {
        _client = client;
        _metadata = metadata;
    }

    /// <summary>
    /// Fetch a live snapshot and calculate all estimates. This method makes only
    /// one upstream request; newly seen bonds are enriched separately so a slow
    /// detail lookup never blocks the first quote refresh.
    /// </summary>
    public async Task<MarketSnapshot> GetSnapshotAsync(CancellationToken ct = default)
    {
        var feed = await _client.GetLiveAsync(ct);
        return BuildSnapshot(feed, BeijingClock.Now, isFromCache: false);
    }

    /// <summary>
    /// Fetch static metadata for new bonds in bounded batches. Call Reclassify
    /// afterwards to apply the newly learned type / rating / coupon to the snapshot.
    /// </summary>
    public async Task<int> EnrichMissingAsync(
        MarketSnapshot snapshot,
        int maxItems = 200,
        CancellationToken ct = default)
    {
        var pending = snapshot.Bonds
            .Where(x => _metadata.Get(x.DefinedCode) is null)
            .GroupBy(x => x.DefinedCode)
            .Select(g => g.First())
            .Take(maxItems)
            .ToList();
        if (pending.Count == 0) return 0;

        var added = new ConcurrentBag<BondMetadata>();
        using var gate = new SemaphoreSlim(6, 6);
        var tasks = pending.Select(async quote =>
        {
            await gate.WaitAsync(ct);
            try
            {
                var detail = await FetchDetailWithRetryAsync(quote.DefinedCode, quote.BondCode, ct);
                if (detail is not null) added.Add(detail);
            }
            finally
            {
                gate.Release();
            }
        });
        await Task.WhenAll(tasks);
        var count = _metadata.AddRange(added);
        await _metadata.SaveExtraAsync(ct);
        return count;
    }

    /// <summary>Re-apply classifications without another network request.</summary>
    public MarketSnapshot Reclassify(MarketSnapshot snapshot)
    {
        var feed = new RawMarketFeed(
            snapshot.SourceTime,
            snapshot.Bonds.Select(x => new RawBondRecord(
                x.DefinedCode, x.BondCode, x.Name, x.TermText, x.RemainingYears,
                x.LatestYieldPct, x.YieldChangeBp, x.TradeTime)).ToList(),
            snapshot.RawRecordCount,
            snapshot.DuplicateCount);
        var rebuilt = BuildSnapshot(feed, snapshot.FetchedAt, snapshot.IsFromCache);
        return rebuilt with { Notice = snapshot.IsFromCache ? snapshot.Notice : rebuilt.Notice };
    }

    private MarketSnapshot BuildSnapshot(RawMarketFeed feed, DateTime fetchedAt, bool isFromCache)
    {
        var quotes = feed.Records
            .Select(r => MarketAnalyzer.CreateQuote(r, _metadata.Get(r.DefinedCode)))
            .ToList();
        var unclassified = quotes.Count(x => !x.IsClassified);
        var notice = unclassified > 0
            ? $"有 {unclassified} 只债券的基础资料正在补全，暂未纳入分类统计。"
            : null;
        return new MarketSnapshot(
            feed.SourceTime,
            fetchedAt,
            quotes,
            feed.RawRecordCount,
            feed.DuplicateCount,
            isFromCache,
            notice);
    }

    private async Task<BondMetadata?> FetchDetailWithRetryAsync(
        string definedCode, string bondCode, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                var detail = await _client.GetMetadataAsync(definedCode, bondCode, ct);
                if (detail is not null) return detail;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
            {
                if (ct.IsCancellationRequested) throw;
            }
            if (attempt == 0) await Task.Delay(400, ct);
        }
        return null;
    }
}
