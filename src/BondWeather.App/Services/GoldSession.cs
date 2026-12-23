namespace BondWeather.App.Services;

/// <summary>
/// Data source for the 黄金 page. The framework defines the load/refresh surface
/// shared with the other pages; the gold price feed (intraday + daily history) and
/// the valuation inputs will be plugged in here in the next iteration.
/// </summary>
public sealed class GoldSession
{
    /// <summary>Full refresh: gold price series (intraday + history) and valuation inputs.</summary>
    public Task RefreshAllAsync(bool includeIntraday = true) => Task.CompletedTask;

    /// <summary>Daily history + valuation refresh (3-hour cadence).</summary>
    public Task RefreshHistoryAsync() => Task.CompletedTask;

    /// <summary>Light real-time refresh (60-second cadence) for the intraday quote.</summary>
    public Task RefreshRealtimeAsync(bool includeIntraday = false) => Task.CompletedTask;
}
