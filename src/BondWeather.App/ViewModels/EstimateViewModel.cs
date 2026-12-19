using System.Windows.Media;
using BondWeather.App.Services;
using BondWeather.App.Ui;
using BondWeather.Core.Models;

namespace BondWeather.App.ViewModels;

public sealed class EstimateViewModel : PageViewModelBase
{
    private readonly MarketSession _session;
    private IReadOnlyList<EstimateCardUi> _rateCards = [];
    private IReadOnlyList<EstimateCardUi> _creditCards = [];
    private IReadOnlyList<EstimateCardUi> _cdCards = [];
    private string _realtimeQuoteLine = "实时行情：--";

    public EstimateViewModel(MarketSession session)
    {
        _session = session;
        Eyebrow = "DAILY EGG ESTIMATE  ·  基金口径估算";
        Title = "今日收蛋预估";
        Subtitle = "按债券基金净值口径估算：日票息 − 修正久期 × 当日收益率变动 + 凸性修正；1 个蛋 = 0.01%，结果为区间而非具体基金净值。";
        _session.Changed += (_, _) => OnSessionChanged();
        RefreshCommand = new AsyncRelayCommand(() => _session.RefreshAsync());
        OnSessionChanged();
    }

    public IReadOnlyList<EstimateCardUi> RateCards
    {
        get => _rateCards;
        private set => SetProperty(ref _rateCards, value);
    }

    public IReadOnlyList<EstimateCardUi> CreditCards
    {
        get => _creditCards;
        private set => SetProperty(ref _creditCards, value);
    }

    public IReadOnlyList<EstimateCardUi> CdCards
    {
        get => _cdCards;
        private set => SetProperty(ref _cdCards, value);
    }

    public string RealtimeQuoteLine
    {
        get => _realtimeQuoteLine;
        private set => SetProperty(ref _realtimeQuoteLine, value);
    }

    public override Task RefreshAsync() => _session.RefreshAsync();

    private void OnSessionChanged()
    {
        IsBusy = _session.IsBusy;
        Error = _session.Error;
        var analysis = _session.EstimateAnalysis;
        if (analysis is null)
        {
            RateCards = [];
            CreditCards = [];
            CdCards = [];
            RealtimeQuoteLine = _session.IsBusy ? "实时行情：加载中…" : "实时行情：--";
            Notice = null;
            return;
        }

        // Only the market-session quote timestamp is exposed here; no local
        // calculation time, sample coverage or cutoff/rest-day wording.
        RealtimeQuoteLine = UiFormat.RealtimeQuote(analysis.SourceTime);
        Notice = analysis.Notice;
        var cards = analysis.EstimateGroups.Select(BuildCard).ToList();
        RateCards = cards.Where(x => x.Group.Group == BondGroup.Rates).ToList();
        CreditCards = cards.Where(x => x.Group.Group == BondGroup.Credit).ToList();
        CdCards = cards.Where(x => x.Group.Group == BondGroup.NegotiableCd).ToList();
    }

    private static EstimateCardUi BuildCard(EstimateGroup group)
    {
        var s = group.Stats;
        var range = group.FundRange;
        var positive = range is { LowEggs: >= 0, HighEggs: > 0 };
        var negative = range is { LowEggs: < 0, HighEggs: <= 0 };
        var background = UiPalette.Freeze(positive ? "#FFF8F2" : negative ? "#F0F8F4" : "#F8F9F6");
        var border = UiPalette.Freeze(positive ? "#F0D9CE" : negative ? "#CBE4D8" : "#DCE5E0");
        var accent = UiPalette.Freeze(positive ? "#C7654F" : negative ? "#2C826B" : "#708481");
        var egg = UiPalette.Freeze(positive ? "#C4801F" : negative ? "#2A7B65" : "#8D7C56");
        var (badgeBg, badgeFg) = WeatherBadge(s.Weather);
        return new EstimateCardUi
        {
            Group = group,
            Title = group.Title,
            Subtitle = group.Subtitle,
            ExtraLabel = group.ExtraLabel ?? "",
            DurationHint = group.DurationHint,
            Stats = s,
            FundRange = range,
            Background = background,
            Border = border,
            Accent = accent,
            EggBrush = egg,
            BadgeBackground = badgeBg,
            BadgeForeground = badgeFg,
        };
    }

    private static (Brush Background, Brush Foreground) WeatherBadge(WeatherKind weather) => weather switch
    {
        WeatherKind.Sunny => (UiPalette.Freeze("#FBE7B7"), UiPalette.Freeze("#74500F")),
        WeatherKind.PartlyCloudy => (UiPalette.Freeze("#DDEBF5"), UiPalette.Freeze("#30607A")),
        WeatherKind.Overcast => (UiPalette.Freeze("#E2EAED"), UiPalette.Freeze("#425B66")),
        WeatherKind.Rainy => (UiPalette.Freeze("#D7EAE3"), UiPalette.Freeze("#215E4E")),
        _ => (UiPalette.Freeze("#E8EEEC"), UiPalette.Muted),
    };
}
