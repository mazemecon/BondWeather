using BondWeather.Core.Models;

namespace BondWeather.App.Services;

/// <summary>The frozen-until-cutoff snapshot used only by the egg estimator.</summary>
public sealed record EstimateState(
    MarketSnapshot Snapshot,
    DateTime CapturedAt,
    YieldCurveShiftSet? CurveShifts = null);
