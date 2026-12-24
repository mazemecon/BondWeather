using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using BondWeather.App.Controls;
using BondWeather.App.ViewModels;
using BondWeather.App.Views;
using BondWeather.Core.Models;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BondWeather.App;

/// <summary>
/// Developer/QA helper enabled only by "--screenshots &lt;dir&gt;". It renders the
/// actual WPF window for each page after live initialization and exits.
/// </summary>
public static class ScreenshotRunner
{
    public static async Task RunAsync(MainWindow window, MainViewModel vm, string directory, App? app = null)
    {
        app?.TraceQa("ScreenshotRunner entered");
        await Task.Delay(3500);
        app?.TraceQa($"clock after initial settle={vm.ClockText}");
        Directory.CreateDirectory(directory);
        window.WindowState = WindowState.Normal;
        window.Width = 1480;
        window.Height = 980;
        window.Left = 40;
        window.Top = 30;
        await WaitUntilAsync(() => !vm.Valuation.IsBusy && (vm.Valuation.HasThermometer || vm.Valuation.HasError), 240000);
        await Task.Delay(900);
        window.UpdateLayout();
        app?.TraceQa($"QA initial load marketBusy={vm.Market.IsBusy}; historyBusy={vm.History.IsBusy}; valuationBusy={vm.Valuation.IsBusy}; thermometer={vm.Valuation.HasThermometer}; score={vm.Valuation.ThermometerScore:F1}; zone='{vm.Valuation.ThermometerZoneLabel}'; verdict='{vm.Valuation.ThermometerVerdictText}'; components={vm.Valuation.ThermometerComponents.Count}; historyPoints={vm.Valuation.ThermometerHistoryPoints.Count}; historyRange='{vm.Valuation.ThermometerHistoryRangeText}'; historyStats='{vm.Valuation.ThermometerHistoryStats}'; equity={vm.Valuation.HasEquityBond}; spread='{vm.Valuation.SpreadText}'; spreadPct='{vm.Valuation.SpreadPercentileText}'; spreadZone='{vm.Valuation.SpreadZoneLabel}'; error='{vm.Valuation.Error}'");
        app?.TraceQa($"QA header market badge='{vm.Market.BadgeText}'; snapshot='{vm.Market.SnapshotLine}'; fetched='{vm.Market.FetchedLine}'; visibleBlocks={FindAllTextBlocks(window).Count(x => x.IsVisible)}; coverageRemoved={!FindAllTextBlocks(window).Any(x => x.IsVisible && (x.Text ?? "").Contains("全市场去重", StringComparison.Ordinal))}; marketSubtitleRemoved={!FindAllTextBlocks(window).Any(x => x.IsVisible && (x.Text ?? "").Contains("上方是三大官方指数", StringComparison.Ordinal))}");
        var scroll = FindBestScrollViewer(window);
        Capture(window, Path.Combine(directory, "01-market.png"));
        if (scroll is not null && scroll.ScrollableHeight > 80)
        {
            scroll.ScrollToVerticalOffset(scroll.ScrollableHeight * 0.5);
            await Task.Delay(250);
            window.UpdateLayout();
            Capture(window, Path.Combine(directory, "01-market-mid.png"));
            scroll.ScrollToEnd();
            await Task.Delay(250);
            window.UpdateLayout();
            Capture(window, Path.Combine(directory, "01-market-bottom.png"));
            scroll.ScrollToTop();
            await Task.Delay(150);
        }
        await RunInteractionsAsync(window, vm, directory, app);
        await CaptureDividendAsync(window, vm, directory, app);
        await CaptureGoldAsync(window, vm, directory, app);
        await CaptureGrowthAsync(window, vm, directory, app);
        await CaptureNarrowLayoutsAsync(window, vm, directory, app);
        await CaptureNarrowDividendAsync(window, vm, directory, app);
        await CaptureNarrowGoldAsync(window, vm, directory, app);
    }

    private static string Num(double value, string format = "F2") =>
        double.IsNaN(value) || double.IsInfinity(value) ? "NaN" : value.ToString(format, System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>QA for the 黄金 page: price markets/ranges, eleven valuation indicators, thermometer history/details and cold threshold.</summary>
    private static async Task CaptureGoldAsync(MainWindow window, MainViewModel vm, string directory, App? app)
    {
        app?.TraceQa("QA gold start");
        var gold = vm.Gold;
        var loadTask = vm.SelectSectionAsync(MainViewModel.GoldSectionKey);
        await WaitUntilAsync(() => loadTask.IsCompleted && !gold.IsBusy, 180000);
        await Task.Delay(700);
        window.UpdateLayout();
        app?.TraceQa($"QA gold section active={vm.IsGoldSection}; title='{vm.WorkspaceTitle}'; tagline='{vm.WorkspaceTagline}'; busy={gold.IsBusy}; badge='{gold.BadgeText}'; snapshot='{gold.SnapshotLine}'; fetched='{gold.FetchedLine}'; error='{gold.Error}'; notice='{gold.Notice}'");
        LogGoldPrice(gold, app, "initial");
        LogGoldValuation(gold, app);
        LogGoldTemperature(gold, app, "initial");

        var scroll = FindBestScrollViewer(window);
        scroll?.ScrollToTop();
        await Task.Delay(200);
        window.UpdateLayout();
        Capture(window, Path.Combine(directory, "14-gold-top.png"));

        // ---- Price market: 现货黄金 XAU ↔ 沪金主连 AU ----
        gold.SelectPriceMarketCommand.Execute("shfe");
        await Task.Delay(600);
        window.UpdateLayout();
        LogGoldPrice(gold, app, "shfe");
        Capture(window, Path.Combine(directory, "14-gold-shanghai.png"));
        foreach (var key in new[] { "1m", "1y" })
        {
            gold.SelectPriceRangeCommand.Execute(key);
            await Task.Delay(280);
            window.UpdateLayout();
            app?.TraceQa($"QA gold shfe price range={key}; text='{gold.PriceRangeText}'; points={gold.PriceChartPoints.Count}; hasChart={gold.HasPriceChart}; price='{gold.PriceText}'; unit='{gold.PriceUnitText}'; source='{gold.PriceSourceText}'; baseline={Num(gold.PriceBaseline)}; message='{gold.PriceChartMessage}'");
            if (key == "1y")
                Capture(window, Path.Combine(directory, "14-gold-shanghai-1y.png"));
        }
        gold.SelectPriceRangeCommand.Execute("intraday");
        await Task.Delay(300);
        gold.SelectPriceMarketCommand.Execute("xau");
        await Task.Delay(450);
        window.UpdateLayout();
        LogGoldPrice(gold, app, "xau-restored");
        Capture(window, Path.Combine(directory, "14-gold-top.png"));

        var valuationBlock = FindByName<Border>(window, "GoldValuationBlock");
        if (valuationBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, valuationBlock, 10);
            Capture(window, Path.Combine(directory, "14-gold-valuation.png"));
        }
        var thermometerBlock = FindByName<Border>(window, "GoldThermometerBlock");
        if (thermometerBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, thermometerBlock, 8);
            Capture(window, Path.Combine(directory, "14-gold-temperature.png"));
        }
        var historyBlock = FindByName<Border>(window, "GoldTemperatureHistoryBlock");
        if (historyBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, historyBlock, 10);
            Capture(window, Path.Combine(directory, "14-gold-temperature-history.png"));
        }
        if (scroll is not null && scroll.ScrollableHeight > 40)
        {
            scroll.ScrollToEnd();
            await Task.Delay(250);
            window.UpdateLayout();
            Capture(window, Path.Combine(directory, "14-gold-bottom.png"));
            scroll.ScrollToTop();
            await Task.Delay(150);
        }

        // ---- Price ranges ----
        foreach (var key in new[] { "1m", "1y", "10y", "all", "intraday" })
        {
            gold.SelectPriceRangeCommand.Execute(key);
            await Task.Delay(220);
            window.UpdateLayout();
            var points = gold.PriceChartPoints;
            var ends = points.Count > 0
                ? $"; first={points[0].Date:yyyy-MM-dd HH:mm}:{Num(points[0].Value)}; last={points[^1].Date:yyyy-MM-dd HH:mm}:{Num(points[^1].Value)}"
                : "";
            app?.TraceQa($"QA gold price range={key}; selected='{gold.PriceRangeOptions.FirstOrDefault(o => o.IsSelected)?.Label}'; text='{gold.PriceRangeText}'; points={points.Count}; hasChart={gold.HasPriceChart}; baseline={Num(gold.PriceBaseline)}; message='{gold.PriceChartMessage}'{ends}");
            if (key is "1y" or "10y")
                Capture(window, Path.Combine(directory, $"14-gold-range-{key}.png"));
        }

        // ---- Temperature observation ranges ----
        foreach (var key in new[] { "5y", "10y", "all" })
        {
            gold.SelectTemperatureRangeCommand.Execute(key);
            await Task.Delay(220);
            window.UpdateLayout();
            app?.TraceQa($"QA gold temperature range={key}; selected='{gold.TemperatureRangeOptions.FirstOrDefault(o => o.IsSelected)?.Label}'; points={gold.TemperatureHistoryPoints.Count}; hasChart={gold.HasThermometerHistory}; rangeText='{gold.TemperatureHistoryRangeText}'; stats='{gold.TemperatureHistoryStats}'");
        }
        gold.SelectTemperatureRangeCommand.Execute("10y");
        await Task.Delay(150);

        // ---- Valuation indicator detail popup (click a card → history curve with 1y/3y/5y/10y/all) ----
        var firstIndicatorButton = FindAllButtons(window).FirstOrDefault(b => b.IsVisible && b.DataContext is GoldValuationIndicatorUi);
        if (firstIndicatorButton is not null) await InvokeButtonAsync(firstIndicatorButton);
        else gold.OpenValuationDetailCommand.Execute("real_yield");
        await Task.Delay(450);
        window.UpdateLayout();
        LogGoldDetail(gold, app, "open");
        Capture(window, Path.Combine(directory, "14-gold-valuation-detail.png"));
        app?.TraceQa($"QA gold valuation detail rangeOptions={string.Join(",", gold.ValuationDetailRangeOptions.Select(o => o.Label + (o.IsSelected ? "*" : "")))}; metricCharts={FindDescendants<TimeSeriesChart>(window).Count(c => c.IsVisible && c.Kind == ChartKind.Metric)}");
        foreach (var rangeKey in new[] { "1y", "3y", "5y", "10y", "all" })
        {
            gold.SelectValuationDetailRangeCommand.Execute(rangeKey);
            await Task.Delay(260);
            window.UpdateLayout();
            LogGoldDetailRange(gold, app, rangeKey);
            if (rangeKey is "1y" or "10y")
                Capture(window, Path.Combine(directory, $"14-gold-valuation-detail-{rangeKey}.png"));
        }
        gold.OpenValuationDetailCommand.Execute("gold_aisc_ratio");
        await Task.Delay(400);
        window.UpdateLayout();
        LogGoldDetail(gold, app, "gold_aisc_ratio");
        Capture(window, Path.Combine(directory, "14-gold-valuation-detail-aisc.png"));
        gold.OpenValuationDetailCommand.Execute("central_bank_buying");
        await Task.Delay(400);
        window.UpdateLayout();
        LogGoldDetail(gold, app, "central_bank_buying");
        Capture(window, Path.Combine(directory, "14-gold-valuation-detail-cb.png"));
        gold.CloseValuationDetailCommand.Execute(null);
        await Task.Delay(250);
        app?.TraceQa($"QA gold valuation detail closed={!gold.IsValuationDetailOpen}");

        // ---- Cold threshold: gauge + temperature charts follow the slider ----
        var coldSlider = thermometerBlock is null ? null : FindDescendants<Slider>(thermometerBlock).FirstOrDefault();
        if (coldSlider is not null) coldSlider.Value = 30; else gold.ColdThreshold = 30;
        await Task.Delay(250);
        window.UpdateLayout();
        var gauge = FindDescendant<ThermometerGauge>(window);
        var tempCharts = FindDescendants<TimeSeriesChart>(window).Where(c => c.IsVisible && c.Kind == ChartKind.Temperature).ToList();
        app?.TraceQa($"QA gold coldThreshold changed='{gold.ColdThresholdText}' value={gold.ColdThreshold}; viaSlider={coldSlider is not null}; slider={coldSlider?.Value}; gaugeThreshold={gauge?.Threshold}; tempCharts={tempCharts.Count}; chartThresholds='{string.Join(",", tempCharts.Select(c => c.ColdThreshold).Distinct())}'");
        if (historyBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, historyBlock, 10);
            Capture(window, Path.Combine(directory, "14-gold-temperature-cold30.png"));
        }
        if (coldSlider is not null) coldSlider.Value = 40; else gold.ColdThreshold = 40;
        await Task.Delay(220);
        app?.TraceQa($"QA gold coldThreshold restored='{gold.ColdThresholdText}' value={gold.ColdThreshold}; slider={coldSlider?.Value}");

        // ---- Full refresh from the gold page ----
        var refreshTask = gold.RefreshAsync();
        await WaitUntilAsync(() => refreshTask.IsCompleted && !gold.IsBusy, 180000);
        await Task.Delay(500);
        window.UpdateLayout();
        app?.TraceQa($"QA gold refresh done={refreshTask.IsCompleted}; badge='{gold.BadgeText}'; price='{gold.PriceText}'; range='{gold.PriceRangeText}'; valuationRows={gold.ValuationIndicators.Count(x => x.HasValue)}/{gold.ValuationIndicators.Count}; temp='{gold.TemperatureScoreText}'; historyPoints={gold.TemperatureHistoryPoints.Count}; error='{gold.Error}'; notice='{gold.Notice}'");

        await vm.SelectSectionAsync(MainViewModel.BondSectionKey);
        await Task.Delay(250);
        app?.TraceQa($"QA gold switchedBack bond={vm.IsBondSection}; title='{vm.WorkspaceTitle}'");
        app?.TraceQa("QA gold done");
    }

    private static void LogGoldPrice(GoldViewModel gold, App? app, string stage)
    {
        var ends = gold.PriceChartPoints.Count > 0
            ? $"; first={gold.PriceChartPoints[0].Date:yyyy-MM-dd HH:mm}:{Num(gold.PriceChartPoints[0].Value)}; last={gold.PriceChartPoints[^1].Date:yyyy-MM-dd HH:mm}:{Num(gold.PriceChartPoints[^1].Value)}"
            : "";
        app?.TraceQa($"QA gold price {stage}: market='{gold.PriceMarketOptions.FirstOrDefault(o => o.IsSelected)?.Label}'; marketOptions='{string.Join(",", gold.PriceMarketOptions.Select(o => o.Label + (o.IsSelected ? "*" : "")))}'; unit='{gold.PriceUnitText}'; text='{gold.PriceText}'; change='{gold.PriceChangeText}'; updated='{gold.PriceUpdatedText}'; range='{gold.PriceRangeText}'; baseline={Num(gold.PriceBaseline)}; points={gold.PriceChartPoints.Count}; hasChart={gold.HasPriceChart}; message='{gold.PriceChartMessage}'; source='{gold.PriceSourceText}'; snapshot='{gold.SnapshotLine}'; badge='{gold.BadgeText}'; rangeOptions='{string.Join(",", gold.PriceRangeOptions.Select(o => o.Label + (o.IsSelected ? "*" : "")))}'{ends}");
    }

    private static void LogGoldValuation(GoldViewModel gold, App? app)
    {
        app?.TraceQa($"QA gold valuation has={gold.HasValuation}; verdict='{gold.ValuationVerdictText}'; date='{gold.ValuationDateText}'; rows={gold.ValuationIndicators.Count}; available={gold.ValuationIndicators.Count(x => x.HasValue)}/{gold.ValuationIndicators.Count}; note='{gold.ValuationNote}'; source='{gold.ValuationSourceText}'");
        foreach (var row in gold.ValuationIndicators)
        {
            app?.TraceQa($"QA gold valuation row={row.Key}; name='{row.Name}'; role='{row.Role}'; value='{row.ValueText}'; percentile='{row.PercentileText}'; heat='{row.HeatText}'; hasValue={row.HasValue}; note='{row.Note}'; hint='{row.Hint}'");
        }
    }

    private static void LogGoldTemperature(GoldViewModel gold, App? app, string stage)
    {
        app?.TraceQa($"QA gold temperature {stage} has={gold.HasThermometer}; score='{gold.TemperatureScoreText}'; zone='{gold.TemperatureZoneLabel}'; verdict='{gold.TemperatureVerdictText}'; comment='{gold.TemperatureComment}'; components={gold.TemperatureComponents.Count}; history={gold.HasThermometerHistory}; historyPoints={gold.TemperatureHistoryPoints.Count}; range='{gold.TemperatureRangeOptions.FirstOrDefault(o => o.IsSelected)?.Label}'; historyRange='{gold.TemperatureHistoryRangeText}'; historyStats='{gold.TemperatureHistoryStats}'; coldThreshold='{gold.ColdThresholdText}'; badge='{gold.TemperatureBadgeText}'; empty='{gold.TemperatureEmptyText}'; source='{gold.TemperatureSourceLine}'");
        app?.TraceQa("QA gold temperature components: " + string.Join(" | ", gold.TemperatureComponents.Select(c => $"{c.Name}={c.Role}/{c.ValueText}/{c.PercentileText}/{c.HeatText}/{c.ContributionText}")));
        if (gold.TemperatureHistoryPoints.Count > 0)
        {
            var first = gold.TemperatureHistoryPoints[0];
            var last = gold.TemperatureHistoryPoints[^1];
            app?.TraceQa($"QA gold temperature history first={first.Date:yyyy-MM-dd}:{Num(first.Value, "F1")}; last={last.Date:yyyy-MM-dd}:{Num(last.Value, "F1")}; matchesCurrent={Math.Abs(last.Value - gold.TemperatureScore) < 0.05}");
        }
    }

    private static void LogGoldDetail(GoldViewModel gold, App? app, string stage)
    {
        var d = gold.ValuationDetail;
        if (d is null)
        {
            app?.TraceQa($"QA gold valuation detail {stage} open={gold.IsValuationDetailOpen}; detail=null");
            return;
        }
        var first = d.Points.Count > 0 ? d.Points[0].Date.ToString("yyyy-MM-dd") : "-";
        var last = d.Points.Count > 0 ? d.Points[^1].Date.ToString("yyyy-MM-dd") : "-";
        app?.TraceQa($"QA gold valuation detail {stage} open={gold.IsValuationDetailOpen}; key={d.Key}; name='{d.Name}'; role='{d.Role}'; value='{d.ValueText}'; percentile='{d.PercentileText}'; heat='{d.HeatText}'; latest='{d.LatestText}'; window='{d.WindowStatsText}'; range='{d.RangeText}'; stats='{d.StatsText}'; points={d.Points.Count}; hasChart={d.HasChart}; first={first}; last={last}; footnote='{d.Footnote}'");
    }

    private static void LogGoldDetailRange(GoldViewModel gold, App? app, string rangeKey)
    {
        var d = gold.ValuationDetail;
        if (d is null) return;
        var selected = gold.ValuationDetailRangeOptions.FirstOrDefault(o => o.IsSelected)?.Label ?? "";
        var ends = d.Points.Count > 0 ? $"; first={d.Points[0].Date:yyyy-MM-dd}; last={d.Points[^1].Date:yyyy-MM-dd}" : "";
        app?.TraceQa($"QA gold valuation detail range={rangeKey}; selected='{selected}'; key={d.Key}; rangeText='{d.RangeText}'; stats='{d.StatsText}'; points={d.Points.Count}{ends}");
    }

    private static async Task CaptureNarrowGoldAsync(MainWindow window, MainViewModel vm, string directory, App? app)
    {
        var gold = vm.Gold;
        var loadTask = vm.SelectSectionAsync(MainViewModel.GoldSectionKey);
        await WaitUntilAsync(() => loadTask.IsCompleted && !gold.IsBusy, 120000);
        await Task.Delay(500);
        window.UpdateLayout();
        app?.TraceQa($"QA narrow gold active={vm.IsGoldSection}; actual={window.ActualWidth:F0}x{window.ActualHeight:F0}; price='{gold.PriceText}'; priceRange='{gold.PriceRangeText}'; pricePoints={gold.PriceChartPoints.Count}; valuationRows={gold.ValuationIndicators.Count(x => x.HasValue)}/{gold.ValuationIndicators.Count}; temp='{gold.TemperatureScoreText}'; historyPoints={gold.TemperatureHistoryPoints.Count}; coldThreshold='{gold.ColdThresholdText}'");
        var scroll = FindBestScrollViewer(window);
        scroll?.ScrollToTop();
        await Task.Delay(150);
        window.UpdateLayout();
        Capture(window, Path.Combine(directory, "13-narrow-gold.png"));
        var valuationBlock = FindByName<Border>(window, "GoldValuationBlock");
        if (valuationBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, valuationBlock, 10);
            Capture(window, Path.Combine(directory, "13-narrow-gold-valuation.png"));
        }
        gold.OpenValuationDetailCommand.Execute("real_yield");
        await Task.Delay(450);
        window.UpdateLayout();
        LogGoldDetail(gold, app, "narrow");
        Capture(window, Path.Combine(directory, "13-narrow-gold-valuation-detail.png"));
        gold.CloseValuationDetailCommand.Execute(null);
        await Task.Delay(250);
        var thermometerBlock = FindByName<Border>(window, "GoldThermometerBlock");
        if (thermometerBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, thermometerBlock, 8);
            Capture(window, Path.Combine(directory, "13-narrow-gold-temperature.png"));
        }
        var historyBlock = FindByName<Border>(window, "GoldTemperatureHistoryBlock");
        if (historyBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, historyBlock, 10);
            Capture(window, Path.Combine(directory, "13-narrow-gold-temperature-history.png"));
        }
        scroll?.ScrollToTop();
        await Task.Delay(150);
        await vm.SelectSectionAsync(MainViewModel.BondSectionKey);
        await Task.Delay(200);
    }

    /// <summary>QA for the 红利 page: intraday cards, one-index valuation cards switched top-right, indicator popup and gold-style thermometer.</summary>
    private static async Task CaptureDividendAsync(MainWindow window, MainViewModel vm, string directory, App? app)
    {
        app?.TraceQa("QA dividend start");
        var dividend = vm.Dividend;
        var loadTask = vm.SelectSectionAsync(MainViewModel.DividendSectionKey);
        await Task.Delay(80);
        window.UpdateLayout();
        app?.TraceQa($"QA dividend section active={vm.IsDividendSection}; title='{vm.WorkspaceTitle}'; tagline='{vm.WorkspaceTagline}'; refresh='{vm.RefreshButtonText}'; footer='{vm.FooterHint}'; busy={dividend.IsBusy}; cards={dividend.Cards.Count}");
        await WaitUntilAsync(() => loadTask.IsCompleted && !dividend.IsBusy, 240000);
        await Task.Delay(700);
        window.UpdateLayout();
        foreach (var c in dividend.Cards)
        {
            app?.TraceQa($"QA dividend card id={c.IndexId}; code={c.Code}; name={c.Name}; hasData={c.HasData}; hasChart={c.HasChart}; points={c.ChartPoints.Count}; latest={c.LatestValueText}; daily='{c.DailyText}'; latestAt='{c.LatestDateText}'; range='{c.RangeText}'; rangeReturn='{c.RangeReturnText}'; baseline={c.BaselineValue.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}; live={c.IsLive}; cache={c.IsFromCache}; message='{c.ChartMessage}'");
        }
        app?.TraceQa($"QA dividend summary badge='{dividend.BadgeText}'; snapshot='{dividend.SnapshotLine}'; fetched='{dividend.FetchedLine}'; withData={dividend.Cards.Count(c => c.HasData)}/6; live={dividend.Cards.Count(c => c.IsLive)}/6; intradayCharts={dividend.Cards.Count(c => c.HasChart)}/6; rangeChipsOnCards={FindAllRadioButtons(window).Count(r => r.IsVisible && r.GroupName == "DividendRange")}; valuationChips={FindAllRadioButtons(window).Count(r => r.IsVisible && r.GroupName == "DividendValuationIndex")}; temperatureChips={FindAllRadioButtons(window).Count(r => r.IsVisible && r.GroupName == "DividendTemperatureIndex")}; error='{dividend.Error}'; notice='{dividend.Notice}'");
        Capture(window, Path.Combine(directory, "12-dividend.png"));

        // ---- Valuation block: one index at a time, switched from the top-right chips ----
        var valuationBlock = FindByName<Border>(window, "ValuationBlock");
        if (valuationBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, valuationBlock, 10);
            Capture(window, Path.Combine(directory, "12-dividend-valuation.png"));
        }
        app?.TraceQa($"QA dividend valuation visible={valuationBlock is not null}; index={dividend.ValuationIndexId}; options='{string.Join(",", dividend.ValuationIndexOptions.Select(o => o.Label + (o.IsSelected ? "*" : "")))}'");
        LogValuation(dividend, app, "initial");
        var valuationCardButtons = FindAllButtons(window).Where(b => b.IsVisible && b.DataContext is DividendValuationIndicatorUi).ToList();
        app?.TraceQa($"QA dividend valuation visibleCards={valuationCardButtons.Count}; cardKeys='{string.Join(",", valuationCardButtons.Select(b => ((DividendValuationIndicatorUi)b.DataContext).Key))}'");

        // Switch to SPCLLHCP and HSSCSOY (six indicators, weights 25 / 25 / 20 / 20 / 5 / 5) and back via the command.
        foreach (var id in new[] { "spcllhcp", "hsscsoy" })
        {
            dividend.SelectValuationIndexCommand.Execute(id);
            await Task.Delay(350);
            window.UpdateLayout();
            LogValuation(dividend, app, id);
            if (valuationBlock is not null)
            {
                await ScrollElementIntoViewAsync(window, valuationBlock, 10);
                Capture(window, Path.Combine(directory, $"12-dividend-valuation-{id}.png"));
            }
        }
        dividend.SelectValuationIndexCommand.Execute("h30269");
        await Task.Delay(300);
        window.UpdateLayout();

        // ---- Valuation indicator popup: click a card, fixed-window stats + range-switched history curve ----
        var firstValuationCard = FindAllButtons(window).FirstOrDefault(b => b.IsVisible && b.DataContext is DividendValuationIndicatorUi card && card.HasValue);
        if (firstValuationCard is not null) await InvokeButtonAsync(firstValuationCard);
        else dividend.OpenValuationDetailCommand.Execute("dividend_yield");
        await Task.Delay(500);
        window.UpdateLayout();
        LogValuationDetail(dividend, app, "open");
        Capture(window, Path.Combine(directory, "12-dividend-valuation-detail.png"));
        app?.TraceQa($"QA dividend valuation detail rangeOptions={string.Join(",", dividend.ValuationDetailRangeOptions.Select(o => o.Label + (o.IsSelected ? "*" : "")))}; metricCharts={FindDescendants<TimeSeriesChart>(window).Count(c => c.IsVisible && c.Kind == ChartKind.Metric)}");
        foreach (var key in new[] { "1y", "3y", "5y", "10y", "all" })
        {
            dividend.SelectValuationDetailRangeCommand.Execute(key);
            await Task.Delay(280);
            window.UpdateLayout();
            LogValuationDetailRange(dividend, app, key);
            if (key is "1y" or "3y" or "5y" or "10y")
                Capture(window, Path.Combine(directory, $"12-dividend-valuation-detail-{key}.png"));
        }
        // Open a second indicator (spread, reverse-scored) on the same index while the popup is open.
        dividend.OpenValuationDetailCommand.Execute("spread");
        await Task.Delay(350);
        dividend.SelectValuationDetailRangeCommand.Execute("10y");
        await Task.Delay(300);
        window.UpdateLayout();
        LogValuationDetail(dividend, app, "spread");
        Capture(window, Path.Combine(directory, "12-dividend-valuation-detail-spread.png"));
        dividend.CloseValuationDetailCommand.Execute(null);
        await Task.Delay(250);
        app?.TraceQa($"QA dividend valuation detail closed={!dividend.IsValuationDetailOpen}");

        // ROE has been removed from the model (v1.24.0): requesting its detail must be rejected.
        dividend.OpenValuationDetailCommand.Execute("roe");
        await Task.Delay(200);
        window.UpdateLayout();
        LogValuationDetail(dividend, app, "removed-roe");
        dividend.CloseValuationDetailCommand.Execute(null);
        dividend.SelectValuationIndexCommand.Execute("h30269");
        await Task.Delay(300);
        window.UpdateLayout();

        // ---- Thermometer block (gold-style): composite by default, switch to single indices top-right ----
        var temperatureBlock = FindByName<Border>(window, "TemperatureBlock");
        if (temperatureBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, temperatureBlock, 10);
            Capture(window, Path.Combine(directory, "12-dividend-temperature.png"));
        }
        app?.TraceQa($"QA dividend temperature visible={temperatureBlock is not null}; options='{string.Join(",", dividend.TemperatureIndexOptions.Select(o => o.Label + (o.IsSelected ? "*" : "")))}'; temperatureChips={FindAllRadioButtons(window).Count(r => r.IsVisible && r.GroupName == "DividendTemperatureIndex")}");
        LogDividendTemperature(dividend, app, "composite");

        var historyBlock = FindByName<Border>(window, "DividendTemperatureHistoryBlock");
        if (historyBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, historyBlock, 10);
            Capture(window, Path.Combine(directory, "12-dividend-temperature-history.png"));
        }

        foreach (var key in new[] { "h30269", "spcllhcp", "hsscsoy", "composite" })
        {
            dividend.SelectTemperatureIndexCommand.Execute(key);
            await Task.Delay(350);
            window.UpdateLayout();
            LogDividendTemperature(dividend, app, key);
            if (temperatureBlock is not null)
            {
                await ScrollElementIntoViewAsync(window, temperatureBlock, 10);
                Capture(window, Path.Combine(directory, $"12-dividend-temperature-{key}.png"));
            }
        }

        // Range chips on the temperature history block.
        foreach (var key in new[] { "5y", "all", "10y" })
        {
            dividend.SelectTemperatureRangeCommand.Execute(key);
            await Task.Delay(280);
            window.UpdateLayout();
            app?.TraceQa($"QA dividend temperature range={key}; selected='{dividend.TemperatureRangeOptions.FirstOrDefault(o => o.IsSelected)?.Label}'; points={dividend.TemperatureHistoryPoints.Count}; rangeText='{dividend.TemperatureHistoryRangeText}'; stats='{dividend.TemperatureHistoryStats}'");
            if (key is "5y" or "all")
            {
                if (historyBlock is not null) await ScrollElementIntoViewAsync(window, historyBlock, 10);
                Capture(window, Path.Combine(directory, $"12-dividend-temperature-history-{key}.png"));
            }
        }

        // Threshold interaction: the custom cold threshold is reflected on the gauge + temperature history curve.
        var dividendColdSlider = temperatureBlock is null ? null : FindDescendants<Slider>(temperatureBlock).FirstOrDefault();
        if (dividendColdSlider is not null) dividendColdSlider.Value = 30; else dividend.ColdThreshold = 30;
        await Task.Delay(280);
        window.UpdateLayout();
        var dividendTempThresholds = FindDescendants<TimeSeriesChart>(window)
            .Where(c => c.IsVisible && c.Kind == ChartKind.Temperature)
            .Select(c => c.ColdThreshold).Distinct().ToList();
        app?.TraceQa($"QA dividend temperature coldThreshold changed='{dividend.ColdThresholdText}' value={dividend.ColdThreshold}; viaSlider={dividendColdSlider is not null}; slider={dividendColdSlider?.Value}; chartThresholds='{string.Join(",", dividendTempThresholds)}'");
        if (historyBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, historyBlock, 10);
            Capture(window, Path.Combine(directory, "12-dividend-temperature-cold30.png"));
        }
        if (dividendColdSlider is not null) dividendColdSlider.Value = 40; else dividend.ColdThreshold = 40;
        await Task.Delay(220);
        app?.TraceQa($"QA dividend temperature coldThreshold restored='{dividend.ColdThresholdText}' value={dividend.ColdThreshold}; slider={dividendColdSlider?.Value}");

        var scroll = FindBestScrollViewer(window);
        if (scroll is not null && scroll.ScrollableHeight > 40)
        {
            scroll.ScrollToEnd();
            await Task.Delay(250);
            window.UpdateLayout();
            Capture(window, Path.Combine(directory, "12-dividend-bottom.png"));
            scroll.ScrollToTop();
            await Task.Delay(150);
        }

        // ---- Intraday detail popup: click the first card, then walk through the ranges ----
        var firstCardButton = FindAllButtons(window).FirstOrDefault(b => b.IsVisible && b.DataContext is DividendIndexCardUi);
        if (firstCardButton is not null) await InvokeButtonAsync(firstCardButton);
        else dividend.OpenCardCommand.Execute("h30269");
        await Task.Delay(450);
        window.UpdateLayout();
        LogDetail(dividend, app, "open");
        Capture(window, Path.Combine(directory, "12-dividend-detail.png"));

        foreach (var key in new[] { "1m", "3m", "6m", "3y", "5y", "10y", "all", "intraday" })
        {
            dividend.SelectDetailRangeCommand.Execute(key);
            await Task.Delay(320);
            window.UpdateLayout();
            LogDetail(dividend, app, key);
            if (key is "1m" or "10y" or "all" or "intraday")
                Capture(window, Path.Combine(directory, $"12-dividend-detail-{key}.png"));
        }

        // SPCLLHCP: CNBC serves only ~3 years of daily bars, so 近10年 shows all available data with a note.
        dividend.OpenCardCommand.Execute("spcllhcp");
        dividend.SelectDetailRangeCommand.Execute("10y");
        await Task.Delay(400);
        window.UpdateLayout();
        LogDetail(dividend, app, "spcllhcp-10y");
        Capture(window, Path.Combine(directory, "12-dividend-detail-spcllhcp-10y.png"));
        dividend.SelectDetailRangeCommand.Execute("1y");
        await Task.Delay(250);
        dividend.CloseCardCommand.Execute(null);
        await Task.Delay(250);
        app?.TraceQa($"QA dividend detail closed={!dividend.IsDetailOpen}");

        // The top-bar refresh command must refresh the dividend page while it is active.
        var refreshTask = dividend.RefreshAsync();
        await WaitUntilAsync(() => refreshTask.IsCompleted && !dividend.IsBusy, 180000);
        await Task.Delay(400);
        window.UpdateLayout();
        app?.TraceQa($"QA dividend refresh done={refreshTask.IsCompleted}; withData={dividend.Cards.Count(c => c.HasData)}/6; live={dividend.Cards.Count(c => c.IsLive)}/6; charts={dividend.Cards.Count(c => c.HasChart)}; badge='{dividend.BadgeText}'; valuation='{dividend.ValuationDateText}'; valuationVerdict='{dividend.ValuationVerdictText}'; valuationIndex={dividend.ValuationIndexId}; indicators={dividend.ValuationIndicators.Count}; temperatureIndex={dividend.TemperatureIndexKey}; temperature='{dividend.TemperatureScoreText}'; temperatureVerdict='{dividend.TemperatureVerdictText}'; notice='{dividend.Notice}'; error='{dividend.Error}'");

        await vm.SelectSectionAsync(MainViewModel.BondSectionKey);
        await Task.Delay(250);
        app?.TraceQa($"QA dividend switchedBack bond={vm.IsBondSection}; title='{vm.WorkspaceTitle}'");
    }

    private static void LogDetail(DividendViewModel dividend, App? app, string stage)
    {
        var d = dividend.DetailCard;
        if (d is null)
        {
            app?.TraceQa($"QA dividend detail {stage} open={dividend.IsDetailOpen}; card=null");
            return;
        }
        app?.TraceQa($"QA dividend detail {stage} open={dividend.IsDetailOpen}; id={d.IndexId}; range='{dividend.DetailRangeLabel}'; hasChart={d.HasChart}; points={d.ChartPoints.Count}; latest={d.LatestValueText}; daily='{d.DailyText}'; latestAt='{d.LatestDateText}'; rangeText='{d.RangeText}'; rangeReturn='{d.RangeReturnText}'; showAnnualized={d.ShowAnnualized}; statColumns={d.StatColumns}; annualized='{d.AnnualizedReturnText}'; annualizedSub='{d.AnnualizedSubText}'; high={d.PeriodHighText}; low={d.PeriodLowText}; up={d.UpDaysText}; down={d.DownDaysText}; samples='{d.TradingDaysText}'; span='{d.SpanNote}'; message='{d.ChartMessage}'");
    }

    private static void LogValuation(DividendViewModel dividend, App? app, string stage)
    {
        app?.TraceQa($"QA dividend valuation {stage} index={dividend.ValuationIndexId}; has={dividend.HasValuation}; verdict='{dividend.ValuationVerdictText}'; date='{dividend.ValuationDateText}'; fetch='{dividend.ValuationFetchText}'; indicators={dividend.ValuationIndicators.Count}; chips='{string.Join(",", dividend.ValuationIndexOptions.Select(o => o.Label + (o.IsSelected ? "*" : "")))}'");
        app?.TraceQa($"QA dividend valuation indicators {stage}: " + string.Join(" | ", dividend.ValuationIndicators.Select(i => $"{i.Key}/{i.Name}='{i.ValueText}'/[{i.PercentileText}]/{i.HeatText}/heat={Num(i.HeatScore, "F0")}/hasValue={i.HasValue}/role='{i.Role}'/note='{i.Note}'")));
    }

    private static void LogValuationDetail(DividendViewModel dividend, App? app, string stage)
    {
        var d = dividend.ValuationDetail;
        if (d is null)
        {
            app?.TraceQa($"QA dividend valuation detail {stage} open={dividend.IsValuationDetailOpen}; detail=null");
            return;
        }
        var first = d.Points.Count > 0 ? $"{d.Points[0].Date:yyyy-MM-dd}:{d.Points[0].Value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}" : "-";
        var last = d.Points.Count > 0 ? $"{d.Points[^1].Date:yyyy-MM-dd}:{d.Points[^1].Value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}" : "-";
        app?.TraceQa($"QA dividend valuation detail {stage} open={dividend.IsValuationDetailOpen}; index={d.IndexId}; key={d.Key}; name='{d.Name}'; role='{d.Role}'; indexLine='{d.IndexLine}'; value='{d.ValueText}'; percentile='{d.PercentileText}'; heat='{d.HeatText}'; window='{d.WindowText}'; range='{d.RangeText}'; stats='{d.StatsText}'; points={d.Points.Count}; hasChart={d.HasChart}; first={first}; last={last}; footnote='{d.Footnote}'");
    }

    private static void LogValuationDetailRange(DividendViewModel dividend, App? app, string key)
    {
        var d = dividend.ValuationDetail;
        if (d is null) return;
        var selected = dividend.ValuationDetailRangeOptions.FirstOrDefault(o => o.IsSelected)?.Label ?? "";
        var first = d.Points.Count > 0 ? $"{d.Points[0].Date:yyyy-MM-dd}" : "-";
        var last = d.Points.Count > 0 ? $"{d.Points[^1].Date:yyyy-MM-dd}" : "-";
        app?.TraceQa($"QA dividend valuation detail range={key}; selected='{selected}'; key={d.Key}; index={d.IndexId}; points={d.Points.Count}; span={first}~{last}; rangeText='{d.RangeText}'; stats='{d.StatsText}'");
    }

    private static void LogDividendTemperature(DividendViewModel dividend, App? app, string stage)
    {
        app?.TraceQa($"QA dividend temperature {stage} index={dividend.TemperatureIndexKey}; score='{dividend.TemperatureScoreText}' ({Num(dividend.TemperatureScore, "F1")}); zone='{dividend.TemperatureZoneLabel}'; verdict='{dividend.TemperatureVerdictText}'; scoreLabel='{dividend.TemperatureScoreLabel}'; badge='{dividend.TemperatureBadgeText}'; hasThermometer={dividend.HasThermometer}; components={dividend.TemperatureComponents.Count}; history={dividend.TemperatureHistoryPoints.Count}; historyRange='{dividend.TemperatureHistoryRangeText}'; historyStats='{dividend.TemperatureHistoryStats}'; hasHistory={dividend.HasThermometerHistory}; chips='{string.Join(",", dividend.TemperatureIndexOptions.Select(o => o.Label + (o.IsSelected ? "*" : "")))}'");
        if (dividend.TemperatureComponents.Count > 0)
            app?.TraceQa($"QA dividend temperature components {stage}: " + string.Join(" | ", dividend.TemperatureComponents.Select(c => $"{c.Name}='{c.ValueText}'/[{c.PercentileText}]/{c.HeatText}/{c.ContributionText}/role='{c.Role}'")));
    }

    /// <summary>QA for the 红利 page at the minimum supported window width (1240x820).</summary>
    private static async Task CaptureNarrowDividendAsync(MainWindow window, MainViewModel vm, string directory, App? app)
    {
        var dividend = vm.Dividend;
        var loadTask = vm.SelectSectionAsync(MainViewModel.DividendSectionKey);
        await WaitUntilAsync(() => loadTask.IsCompleted && !dividend.IsBusy, 120000);
        await Task.Delay(500);
        window.UpdateLayout();
        app?.TraceQa($"QA narrow dividend active={vm.IsDividendSection}; actual={window.ActualWidth:F0}x{window.ActualHeight:F0}; withData={dividend.Cards.Count(c => c.HasData)}/6; charts={dividend.Cards.Count(c => c.HasChart)}/6; live={dividend.Cards.Count(c => c.IsLive)}/6; valuationIndex={dividend.ValuationIndexId}; indicators={dividend.ValuationIndicators.Count}; valuationChips={FindAllRadioButtons(window).Count(r => r.IsVisible && r.GroupName == "DividendValuationIndex")}; temperatureIndex={dividend.TemperatureIndexKey}; temperature='{dividend.TemperatureScoreText}'; temperatureChips={FindAllRadioButtons(window).Count(r => r.IsVisible && r.GroupName == "DividendTemperatureIndex")}");
        Capture(window, Path.Combine(directory, "13-narrow-dividend.png"));
        var valuationBlock = FindByName<Border>(window, "ValuationBlock");
        if (valuationBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, valuationBlock, 10);
            Capture(window, Path.Combine(directory, "13-narrow-dividend-valuation.png"));
        }
        LogValuation(dividend, app, "narrow");
        // Narrow valuation indicator popup: header pill + fixed-window stats + 300px curve + footnote must fit at 1240x820.
        dividend.OpenValuationDetailCommand.Execute("valuation_position");
        await Task.Delay(450);
        window.UpdateLayout();
        LogValuationDetail(dividend, app, "narrow");
        Capture(window, Path.Combine(directory, "13-narrow-dividend-valuation-detail.png"));
        dividend.CloseValuationDetailCommand.Execute(null);
        await Task.Delay(250);

        var temperatureBlock = FindByName<Border>(window, "TemperatureBlock");
        if (temperatureBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, temperatureBlock, 10);
            Capture(window, Path.Combine(directory, "13-narrow-dividend-temperature.png"));
        }
        LogDividendTemperature(dividend, app, "narrow-composite");
        // Switch the thermometer to a single index at the narrow width as well.
        dividend.SelectTemperatureIndexCommand.Execute("h30269");
        await Task.Delay(350);
        window.UpdateLayout();
        LogDividendTemperature(dividend, app, "narrow-h30269");
        if (temperatureBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, temperatureBlock, 10);
            Capture(window, Path.Combine(directory, "13-narrow-dividend-temperature-h30269.png"));
        }
        dividend.SelectTemperatureIndexCommand.Execute("composite");
        await Task.Delay(300);
        var narrowHistory = FindByName<Border>(window, "DividendTemperatureHistoryBlock");
        if (narrowHistory is not null)
        {
            await ScrollElementIntoViewAsync(window, narrowHistory, 10);
            Capture(window, Path.Combine(directory, "13-narrow-dividend-temperature-history.png"));
        }
        // Narrow intraday detail popup: the range chips and stat cards must fit at 1240px.
        dividend.OpenCardCommand.Execute("h30269");
        await Task.Delay(400);
        window.UpdateLayout();
        Capture(window, Path.Combine(directory, "13-narrow-dividend-detail.png"));
        dividend.CloseCardCommand.Execute(null);
        await Task.Delay(200);
        FindBestScrollViewer(window)?.ScrollToTop();
        await Task.Delay(150);
        await vm.SelectSectionAsync(MainViewModel.BondSectionKey);
        await Task.Delay(200);
    }

    /// <summary>QA for the 成长 page: four intraday cards (incl. 恒生互联网), ten-indicator valuation cards (v1.28.0 weighted model), thermometer and the indicator detail popup.</summary>
    private static async Task CaptureGrowthAsync(MainWindow window, MainViewModel vm, string directory, App? app)
    {
        app?.TraceQa("QA growth start");
        var growth = vm.Growth;
        var loadTask = vm.SelectSectionAsync(MainViewModel.GrowthSectionKey);
        await WaitUntilAsync(() => loadTask.IsCompleted && !growth.IsBusy, 180000);
        await Task.Delay(700);
        window.UpdateLayout();
        app?.TraceQa($"QA growth section active={vm.IsGrowthSection}; title='{vm.WorkspaceTitle}'; tagline='{vm.WorkspaceTagline}'; busy={growth.IsBusy}; badge='{growth.BadgeText}'; snapshot='{growth.SnapshotLine}'; fetched='{growth.FetchedLine}'; cards={growth.Cards.Count}; withData={growth.Cards.Count(c => c.HasData)}/4; live={growth.Cards.Count(c => c.IsLive)}/4; intradayCharts={growth.Cards.Count(c => c.HasChart)}/4; error='{growth.Error}'; notice='{growth.Notice}'");
        app?.TraceQa($"QA growth cards '{string.Join(",", growth.Cards.Select(c => c.Name + "=" + c.LatestValueText))}'");
        var scroll = FindBestScrollViewer(window);
        scroll?.ScrollToTop();
        await Task.Delay(200);
        window.UpdateLayout();
        Capture(window, Path.Combine(directory, "13-growth-cards.png"));

        var valuationBlock = FindByName<Border>(window, "ValuationBlock");
        if (valuationBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, valuationBlock, 10);
            Capture(window, Path.Combine(directory, "13-growth-valuation.png"));
        }
        app?.TraceQa($"QA growth valuation index={growth.ValuationIndexId}; verdict='{growth.ValuationVerdictText}'; date='{growth.ValuationDateText}'; fetch='{growth.ValuationFetchText}'; indicators={growth.ValuationIndicators.Count}; available={growth.ValuationIndicators.Count(x => x.HasValue)}; cardKeys='{string.Join(",", growth.ValuationIndicators.Select(x => x.Key))}'");
        app?.TraceQa($"QA growth valuation rows='{string.Join(" | ", growth.ValuationIndicators.Select(x => $"{x.Name}:{x.ValueText}:{x.PercentileText}:{x.HeatText}:{x.Role}"))}'");

        // Switch to another growth index (科创50) and back to the default (中证A500) via the command.
        growth.SelectValuationIndexCommand.Execute("000688");
        await Task.Delay(350);
        window.UpdateLayout();
        app?.TraceQa($"QA growth valuation index=000688; verdict='{growth.ValuationVerdictText}'; available={growth.ValuationIndicators.Count(x => x.HasValue)}; rows='{string.Join(" | ", growth.ValuationIndicators.Select(x => $"{x.Name}:{x.ValueText}:{x.HeatText}"))}'");
        growth.SelectValuationIndexCommand.Execute("000510");
        await Task.Delay(300);
        window.UpdateLayout();

        var firstValuationCard = FindAllButtons(window).FirstOrDefault(b => b.IsVisible && b.DataContext is GrowthValuationIndicatorUi card && card.HasValue);
        if (firstValuationCard is not null) await InvokeButtonAsync(firstValuationCard);
        else growth.OpenValuationDetailCommand.Execute("dividend_yield");
        await Task.Delay(500);
        window.UpdateLayout();
        app?.TraceQa($"QA growth valuation detail open={growth.IsValuationDetailOpen}; name='{growth.ValuationDetail?.Name}'; value='{growth.ValuationDetail?.ValueText}'; percentile='{growth.ValuationDetail?.PercentileText}'; heat='{growth.ValuationDetail?.HeatText}'; window='{growth.ValuationDetail?.WindowText}'; range='{growth.ValuationDetail?.RangeText}'; stats='{growth.ValuationDetail?.StatsText}'; points={growth.ValuationDetail?.Points.Count}; footnote='{growth.ValuationDetail?.Footnote}'");
        Capture(window, Path.Combine(directory, "13-growth-valuation-detail.png"));
        growth.CloseValuationDetailCommand.Execute(null);
        await Task.Delay(250);

        var temperatureBlock = FindByName<Border>(window, "TemperatureBlock");
        if (temperatureBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, temperatureBlock, 10);
            Capture(window, Path.Combine(directory, "13-growth-temperature.png"));
        }
        app?.TraceQa($"QA growth temperature index={growth.TemperatureIndexKey}; score='{growth.TemperatureScoreText}'; zone='{growth.TemperatureZoneLabel}'; verdict='{growth.TemperatureVerdictText}'; components={growth.TemperatureComponents.Count}; historyPoints={growth.TemperatureHistoryPoints.Count}; historyRange='{growth.TemperatureHistoryRangeText}'; historyStats='{growth.TemperatureHistoryStats}'; coldThreshold='{growth.ColdThresholdText}'; badge='{growth.TemperatureBadgeText}'");
        app?.TraceQa($"QA growth temperature rows='{string.Join(" | ", growth.TemperatureComponents.Select(x => $"{x.Name}:{x.ValueText}:{x.HeatText}:{x.Role}:{x.ContributionText}"))}'");
        var historyBlock = FindByName<Border>(window, "GrowthTemperatureHistoryBlock");
        if (historyBlock is not null)
        {
            await ScrollElementIntoViewAsync(window, historyBlock, 10);
            Capture(window, Path.Combine(directory, "13-growth-temperature-history.png"));
        }
        growth.SelectTemperatureIndexCommand.Execute("HSIII");
        await Task.Delay(350);
        window.UpdateLayout();
        app?.TraceQa($"QA growth temperature index=HSIII; score='{growth.TemperatureScoreText}'; zone='{growth.TemperatureZoneLabel}'; verdict='{growth.TemperatureVerdictText}'; components={growth.TemperatureComponents.Count}; historyPoints={growth.TemperatureHistoryPoints.Count}; historyRange='{growth.TemperatureHistoryRangeText}'");
        growth.SelectTemperatureIndexCommand.Execute("composite");
        await Task.Delay(250);
        window.UpdateLayout();

        await vm.SelectSectionAsync(MainViewModel.BondSectionKey);
        await Task.Delay(200);
    }

    private static async Task CaptureNarrowLayoutsAsync(MainWindow window, MainViewModel vm, string directory, App? app)
    {
        if (window.WindowState != WindowState.Normal) window.WindowState = WindowState.Normal;
        await Task.Delay(200);
        window.Width = 1240;
        window.Height = 820;
        await Task.Delay(350);
        app?.TraceQa($"narrow requested=1240x820 actual={window.ActualWidth:F0}x{window.ActualHeight:F0} state={window.WindowState}");
        for (var i = 0; i < 1; i++)
        {
            await Task.Delay(450);
            var scroll = FindBestScrollViewer(window);
            scroll?.ScrollToTop();
            await Task.Delay(150);
            window.UpdateLayout();
            Capture(window, Path.Combine(directory, $"09-narrow-{i + 1}.png"));
            if (i == 0)
            {
                vm.History.OpenDetailCommand.Execute("new_composite");
                await Task.Delay(350);
                window.UpdateLayout();
                Capture(window, Path.Combine(directory, "09-narrow-index-detail.png"));
                vm.History.CloseDetailCommand.Execute(null);
                await Task.Delay(200);

                var categoryButton = FindAllButtons(window).FirstOrDefault(b => b.IsVisible && b.DataContext is CategoryCardUi);
                if (categoryButton is not null)
                {
                    await InvokeButtonAsync(categoryButton);
                    await WaitUntilAsync(() => vm.Market.IsMonthPopupOpen && !vm.Market.IsMonthLoading, 30000);
                    await Task.Delay(300);
                    window.UpdateLayout();
                    Capture(window, Path.Combine(directory, "09-narrow-month-weather.png"));
                    vm.Market.CloseMonthCommand.Execute(null);
                    await Task.Delay(200);
                }

                var estimate = await ScrollEstimateIntoViewAsync(window);
                if (estimate is not null)
                    Capture(window, Path.Combine(directory, "09-narrow-estimate.png"));
                var narrowDrawdown = await ScrollSectionIntoViewAsync<DrawdownView>(window);
                if (narrowDrawdown is not null)
                {
                    Capture(window, Path.Combine(directory, "09-narrow-drawdown.png"));
                    var narrowYieldChart = FindDescendant<DrawdownYieldChart>(window);
                    if (narrowYieldChart is not null)
                    {
                        await ScrollElementIntoViewAsync(window, narrowYieldChart, 24);
                        Capture(window, Path.Combine(directory, "09-narrow-yield.png"));
                    }
                }
                scroll?.ScrollToTop();
                await Task.Delay(150);
            }
        }
        var narrowScroll = FindBestScrollViewer(window);
        var narrowValuation = FindDescendant<ValuationView>(window);
        if (narrowValuation is not null)
        {
            await ScrollElementIntoViewAsync(window, narrowValuation, 8);
            Capture(window, Path.Combine(directory, "10-narrow-valuation-top.png"));
            var narrowTemp = FindDescendants<TimeSeriesChart>(narrowValuation).FirstOrDefault(c => c.Kind == ChartKind.Temperature);
            if (narrowTemp is not null)
            {
                await ScrollElementIntoViewAsync(window, narrowTemp, 70);
                Capture(window, Path.Combine(directory, "10-narrow-valuation-history.png"));
            }
        }
        // Re-open the episodes popup at the minimum supported width to verify all columns fit.
        var narrowPopup = vm.Drawdown;
        narrowPopup.OpenEpisodesCommand.Execute(null);
        await Task.Delay(400);
        window.UpdateLayout();
        Capture(window, Path.Combine(directory, "11-narrow-episodes-popup.png"));
        app?.TraceQa($"QA narrow episodesPopup open={narrowPopup.IsEpisodesPopupOpen}; rows={narrowPopup.Episodes.Count}; threshold={narrowPopup.AppliedThreshold}");
        narrowPopup.CloseEpisodesCommand.Execute(null);
        await Task.Delay(250);
        narrowScroll?.ScrollToTop();
        await Task.Delay(150);
        app?.TraceQa("QA narrow layouts captured at 1240x820");
    }

    private static async Task RunInteractionsAsync(MainWindow window, MainViewModel vm, string directory, App? app)
    {
        app?.TraceQa("QA interactions start");
        await Task.Delay(500);
        window.UpdateLayout();
        var market = vm.Market;
        var history = vm.History;
        app?.TraceQa($"QA indexCards count={history.Cards.Count}; chartPoints='{string.Join(",", history.Cards.Select(c => c.ChartPoints.Count))}'; noteLength={history.IndexNote.Length}");

        // Official-index cards: click the first card and verify the enlarged detail popup.
        var firstIndexButton = FindAllButtons(window).FirstOrDefault(b => b.IsVisible && b.DataContext is IndexCardUi);
        if (firstIndexButton is not null)
        {
            await InvokeButtonAsync(firstIndexButton);
            await Task.Delay(450);
            window.UpdateLayout();
            var oneYearChart = history.DetailChartPoints.Count;
            var legacyModeWords = FindAllTextBlocks(window).Where(x => x.IsVisible)
                .Count(x => x.Text is "累计涨幅" or "指数点位");
            app?.TraceQa($"QA indexDetail open={history.IsDetailOpen}; title={history.DetailTitle}; chart={oneYearChart}; period='{history.DetailPeriodReturnText}'; upDays='{history.DetailUpDaysText}'; range='{history.DetailRangeText}'; legacyModeWords={legacyModeWords}");
            Capture(window, Path.Combine(directory, "06-index-detail.png"));
            history.SelectDetailRangeCommand.Execute("all");
            await Task.Delay(500);
            window.UpdateLayout();
            app?.TraceQa($"QA indexDetailRange all chart={history.DetailChartPoints.Count}; moreThanOneYear={history.DetailChartPoints.Count > oneYearChart}; range='{history.DetailRangeText}'");
            Capture(window, Path.Combine(directory, "06-index-detail-all.png"));
            history.SelectDetailRangeCommand.Execute("1y");
            await Task.Delay(250);
            history.CloseDetailCommand.Execute(null);
            await Task.Delay(250);
            app?.TraceQa($"QA indexDetail closed={!history.IsDetailOpen}");
        }

        var compactButtons = FindAllButtons(window).Count(b => b.DataContext is MatrixCellUi && b.IsVisible);
        app?.TraceQa($"QA market compactDefault={market.IsCompact}; popup={market.IsPopupOpen}; compactCellButtons={compactButtons}");
        app?.TraceQa($"QA weatherCardButtons visible={FindAllButtons(window).Count(b => b.IsVisible && b.DataContext is CategoryCardUi)}");

        // Click a category weather card: month weather popup built from official curve history.
        var categoryButtons = FindAllButtons(window).Where(b => b.IsVisible && b.DataContext is CategoryCardUi).ToList();
        if (categoryButtons.Count > 0)
        {
            foreach (var card in market.Categories.ToList())
            {
                var categoryButton = categoryButtons.FirstOrDefault(b => ReferenceEquals(b.DataContext, card));
                if (categoryButton is null) continue;
                await InvokeButtonAsync(categoryButton);
                await WaitUntilAsync(() => market.IsMonthPopupOpen && !market.IsMonthLoading, 30000);
                await Task.Delay(350);
                window.UpdateLayout();
                var tradingDays = market.MonthCells.Count(c => c.HasWeather);
                var kinds = string.Join("/", market.MonthCells.Where(c => c.HasWeather).Select(c => c.WeatherLabel).Distinct());
                app?.TraceQa($"QA monthWeather open={market.IsMonthPopupOpen}; title={market.MonthTitle}; period={market.MonthPeriodText}; cells={market.MonthCells.Count}; tradingDays={tradingDays}; kinds='{kinds}'; canNext={market.CanGoNextMonth}; error={market.HasMonthError}");
                if (card.Group == BondGroup.Rates)
                {
                    var monthLabels = FindAllTextBlocks(window).Where(x => x.IsVisible).Select(x => x.Text ?? "").ToList();
                    var legacyMonthLabel = new[] { "近一个月晴雨", "官方曲线 · 近一月", "按中债官方收益率曲线" }
                        .FirstOrDefault(x => monthLabels.Any(t => t.Contains(x, StringComparison.Ordinal))) ?? "none";
                    var dailyPercentLabels = monthLabels.Count(t => t.StartsWith("涨 ", StringComparison.Ordinal) && t.EndsWith("%", StringComparison.Ordinal));
                    app?.TraceQa($"QA monthWeatherLabels legacy='{legacyMonthLabel}'; dailyPercentLabels={dailyPercentLabels}");
                    Capture(window, Path.Combine(directory, "07-month-weather.png"));
                    market.PreviousMonthCommand.Execute(null);
                    await WaitUntilAsync(() => !market.IsMonthLoading && market.MonthPeriodText == "2026年11月", 30000);
                    await Task.Delay(300);
                    window.UpdateLayout();
                    var prevTrading = market.MonthCells.Count(c => c.HasWeather);
                    app?.TraceQa($"QA monthWeatherPrev period={market.MonthPeriodText}; cells={market.MonthCells.Count}; tradingDays={prevTrading}; canNext={market.CanGoNextMonth}; error={market.HasMonthError}; message='{market.MonthError}'");
                    Capture(window, Path.Combine(directory, "07-month-weather-prev.png"));
                    market.NextMonthCommand.Execute(null);
                    await WaitUntilAsync(() => !market.IsMonthLoading && market.MonthPeriodText == "2026年12月", 30000);
                    await Task.Delay(300);
                    window.UpdateLayout();
                    app?.TraceQa($"QA monthWeatherBack period={market.MonthPeriodText}; cells={market.MonthCells.Count}; tradingDays={market.MonthCells.Count(c => c.HasWeather)}; canNext={market.CanGoNextMonth}");
                }
                market.CloseMonthCommand.Execute(null);
                await Task.Delay(250);
                app?.TraceQa($"QA monthWeather closed={!market.IsMonthPopupOpen}");
            }
        }
        else
        {
            app?.TraceQa("QA monthWeather skipped: no visible category card button");
        }

        market.ToggleModeCommand.Execute(null);
        await Task.Delay(700);
        window.UpdateLayout();
        Capture(window, Path.Combine(directory, "05-market-expanded.png"));
        var target = market.Sections.FirstOrDefault()?.Rows.FirstOrDefault()?.Cells
            .FirstOrDefault(c => c.IsEnabled && c.Cell.ColumnLabel == "5–7年");
        if (target is not null)
        {
            var buttons = FindAllButtons(window);
            var cellButtons = buttons.Where(b => b.DataContext is MatrixCellUi).ToList();
            app?.TraceQa($"QA buttons={buttons.Count}; cellButtons={cellButtons.Count}; targetVisible={TargetButtonVisibility(target, cellButtons)}");
            var targetButton = cellButtons.FirstOrDefault(b => ReferenceEquals(b.DataContext, target))
                ?? cellButtons.FirstOrDefault(b => b.DataContext is MatrixCellUi c &&
                    c.Cell.RowKey == target.Cell.RowKey && c.Cell.ColumnLabel == target.Cell.ColumnLabel);
            targetButton?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Task.Delay(600);
            window.UpdateLayout();
            var allMatch = market.PopupBonds.All(x =>
                x.Source.Group == target.Cell.Group && x.Source.RowKey == target.Cell.RowKey &&
                x.Source.TermBucket == target.Cell.ColumnLabel);
            var tableScroll = FindDataGridScrollViewer(window);
            app?.TraceQa($"QA popup open={market.IsPopupOpen}; title={market.PopupTitle}; rows={market.PopupBonds.Count}; allMatch={allMatch}; hScroll={tableScroll?.ComputedHorizontalScrollBarVisibility}; vScroll={tableScroll?.ComputedVerticalScrollBarVisibility}");
            Capture(window, Path.Combine(directory, "05-market-cell-popup.png"));
            market.PopupSearchText = "24";
            await Task.Delay(250);
            app?.TraceQa($"QA popupSearch term=24 rows={market.PopupBonds.Count}; narrower={market.PopupBonds.Count < 17}; allContain={market.PopupBonds.All(x => x.Name.Contains("24", StringComparison.Ordinal) || x.Code.Contains("24", StringComparison.Ordinal))}");
            market.ClearPopupSearchCommand.Execute(null);
        }
        else
        {
            app?.TraceQa("QA cellFilter skipped: no populated 5–7Y treasury cell");
        }
        market.ClosePopupCommand.Execute(null);
        await Task.Delay(250);
        market.ToggleModeCommand.Execute(null);
        await Task.Delay(350);
        app?.TraceQa($"QA compactRestored={market.IsCompact}; popupClosed={!market.IsPopupOpen}");

        var estimateView = await ScrollEstimateIntoViewAsync(window);
        if (estimateView is not null)
        {
            await Task.Delay(250);
            window.UpdateLayout();
            Capture(window, Path.Combine(directory, "02-estimate.png"));
            app?.TraceQa($"QA estimates embedded={estimateView.IsVisible}; rateCards={vm.Estimate.RateCards.Count}; creditCards={vm.Estimate.CreditCards.Count}; cdCards={vm.Estimate.CdCards.Count}; quote='{vm.Estimate.RealtimeQuoteLine}'; eggRanges='{string.Join(" | ", vm.Estimate.RateCards.Select(x => x.RangeText).Concat(vm.Estimate.CreditCards.Select(x => x.RangeText)).Concat(vm.Estimate.CdCards.Select(x => x.RangeText)))}'");
            var allCards = vm.Estimate.RateCards.Concat(vm.Estimate.CreditCards).Concat(vm.Estimate.CdCards).ToList();
            var sources = string.Join(",", allCards.Select(x => x.FundRange?.BenchmarkSource ?? "none").Distinct());
            app?.TraceQa($"QA fundModel benchmarkSource='{sources}'; integerEggs={allCards.All(x => x.FundRange is not null && !x.RangeText.Contains('.'))}; allRangesPresent={allCards.All(x => x.FundRange is not null)}");
            var estimateLabels = FindAllTextBlocks(estimateView).Where(x => x.IsVisible).Select(x => x.Text ?? "").ToList();
            var legacyLabel = new[] { "休息日不更新", "本机计算", "估算覆盖" }.FirstOrDefault(x => estimateLabels.Any(t => t.Contains(x, StringComparison.Ordinal))) ?? "none";
            app?.TraceQa($"QA estimateLabels legacy='{legacyLabel}'; realtimeLines={estimateLabels.Count(x => x.StartsWith("实时行情：", StringComparison.Ordinal))}; quote24h={estimateLabels.Any(x => x == "实时行情：2026-12-18 17:00")}");
        }
        else
        {
            app?.TraceQa("QA estimates embedded=False");
        }
        FindBestScrollViewer(window)?.ScrollToTop();
        await Task.Delay(200);

        var drawdown = vm.Drawdown;
        var drawdownView = await ScrollSectionIntoViewAsync<DrawdownView>(window);
        if (drawdownView is not null)
        {
            await Task.Delay(300);
            window.UpdateLayout();
            Capture(window, Path.Combine(directory, "04-drawdown.png"));
            app?.TraceQa($"QA drawdownSection visible={drawdownView.IsVisible}; yieldPoints={drawdown.YieldPoints.Count}; yieldLatest='{drawdown.YieldLatestText}'; yieldChange='{drawdown.YieldLatestChangeText}'; yieldSource='{drawdown.YieldSourceLine}'");
        }
        if (Math.Abs(drawdown.AppliedThreshold - 3.0) > 1e-9)
        {
            drawdown.ThresholdText = "3";
            drawdown.ApplyThresholdCommand.Execute(null);
            await Task.Delay(300);
        }
        app?.TraceQa($"QA drawdown defaultThreshold={drawdown.AppliedThreshold}; episodes={drawdown.Episodes.Count}");
        var before = drawdown.Episodes.Count;
        drawdown.ThresholdText = "2";
        drawdown.ApplyThresholdCommand.Execute(null);
        await Task.Delay(450);
        app?.TraceQa($"QA drawdown threshold={drawdown.AppliedThreshold}; episodes {before}->{drawdown.Episodes.Count}; validation='{drawdown.ValidationMessage}'");
        window.UpdateLayout();
        Capture(window, Path.Combine(directory, "08-drawdown-2pct.png"));
        // Click the "符合条件的历史区间" card to open the episodes popup.
        var episodesButton = FindAllButtons(window).FirstOrDefault(b =>
            b.IsVisible && ReferenceEquals(b.Command, drawdown.OpenEpisodesCommand));
        if (episodesButton is not null)
        {
            await InvokeButtonAsync(episodesButton);
            await Task.Delay(450);
            window.UpdateLayout();
            var popupGrid = FindDescendant<DataGrid>(window, g => g.Name == "EpisodesPopupGrid");
            var popupScroll = popupGrid is null ? null : FindDataGridScrollViewer(popupGrid);
            app?.TraceQa($"QA episodesPopup open={drawdown.IsEpisodesPopupOpen}; rows={drawdown.Episodes.Count}; columns={popupGrid?.Columns.Count}; gridWidth={popupGrid?.ActualWidth:F0}; columnsWidth={popupGrid?.Columns.Sum(c => c.ActualWidth):F0}; hScroll={popupScroll?.ComputedHorizontalScrollBarVisibility}; vScroll={popupScroll?.ComputedVerticalScrollBarVisibility}; badge='{drawdown.EpisodesPopupBadge}'");
            Capture(window, Path.Combine(directory, "11-episodes-popup.png"));
            drawdown.CloseEpisodesCommand.Execute(null);
            await Task.Delay(300);
            app?.TraceQa($"QA episodesPopup closed={!drawdown.IsEpisodesPopupOpen}");
        }
        else
        {
            app?.TraceQa("QA episodesPopup skipped: card button not found");
        }
        var yieldChart = FindDescendant<DrawdownYieldChart>(window);
        if (yieldChart is not null)
        {
            await ScrollElementIntoViewAsync(window, yieldChart, 24);
            Capture(window, Path.Combine(directory, "04-drawdown-yield.png"));
            app?.TraceQa($"QA combinedChart drawdownPoints={yieldChart.DrawdownPoints?.Count}; yieldPoints={yieldChart.YieldPoints?.Count}; sharedDateAxis=True; height={yieldChart.ActualHeight:F0}");
        }
        var drawdownCsv = Path.Combine(directory, "qa-drawdown.csv");
        var exportedEpisodes = drawdown.ExportEpisodesCsv(drawdownCsv);
        app?.TraceQa($"QA drawdownCsv rows={exportedEpisodes}; fileLines={File.ReadAllLines(drawdownCsv).Length}; bytes={new FileInfo(drawdownCsv).Length}");
        drawdown.ThresholdText = "0";
        drawdown.ApplyThresholdCommand.Execute(null);
        await Task.Delay(200);
        app?.TraceQa($"QA drawdown invalid applied={drawdown.AppliedThreshold}; hasValidation={drawdown.HasValidationMessage}; message={drawdown.ValidationMessage}");

        drawdown.ThresholdText = "3";
        drawdown.ApplyThresholdCommand.Execute(null);
        await Task.Delay(250);

        // Valuation sections merged into the bond page: 债市温度计 + 股债性价比.
        var valuation = vm.Valuation;
        var componentSummary = string.Join(" | ", valuation.ThermometerComponents.Select(c =>
            $"{c.Name}={c.ValueText}/{c.PercentileText}/{c.HeatText}/{c.ContributionText}"));
        app?.TraceQa($"QA valuation thermometer has={valuation.HasThermometer}; score={valuation.ThermometerScore:F1}; zone='{valuation.ThermometerZoneLabel}'; verdict='{valuation.ThermometerVerdictText}'; components={valuation.ThermometerComponents.Count}; items='{componentSummary}'; historyPoints={valuation.ThermometerHistoryPoints.Count}; historyRange='{valuation.ThermometerHistoryRangeText}'; historyStats='{valuation.ThermometerHistoryStats}'; source='{valuation.ThermometerSourceLine}'");
        app?.TraceQa($"QA valuation equity has={valuation.HasEquityBond}; spread='{valuation.SpreadText}'; pct='{valuation.SpreadPercentileText}'; zone='{valuation.SpreadZoneLabel}'; pe='{valuation.PeText}'; earnings='{valuation.EarningsYieldText}'; bond='{valuation.BondYieldText}'; ratio='{valuation.RatioText}'; points={valuation.SpreadChartPoints.Count}; range='{valuation.SpreadRangeText}'");
        if (!valuation.HasThermometer || !valuation.HasEquityBond)
            app?.TraceQa($"QA valuation debug error='{valuation.Error}'; notice='{valuation.Notice}'; emptyT='{valuation.ThermometerEmptyText}'; emptyE='{valuation.EquityEmptyText}'");
        var valuationView = FindDescendant<ValuationView>(window);
        if (valuationView is not null)
        {
            await ScrollElementIntoViewAsync(window, valuationView, 8);
            await Task.Delay(200);
            window.UpdateLayout();
            Capture(window, Path.Combine(directory, "10-valuation-top.png"));
            var tempChart = FindDescendants<TimeSeriesChart>(valuationView).FirstOrDefault(c => c.Kind == ChartKind.Temperature);
            if (tempChart is not null)
            {
                await ScrollElementIntoViewAsync(window, tempChart, 62);
                await Task.Delay(150);
                window.UpdateLayout();
                Capture(window, Path.Combine(directory, "10-valuation-history.png"));
                app?.TraceQa($"QA temperatureChart visible={tempChart.IsVisible}; height={tempChart.ActualHeight:F0}; points={valuation.ThermometerHistoryPoints.Count}; coldThreshold={tempChart.ColdThreshold}");
            }
            app?.TraceQa($"QA thermometer coldThreshold='{valuation.ColdThresholdText}' value={valuation.ColdThreshold}; rangeOptions={string.Join(",", valuation.ThermometerRangeOptions.Select(o => o.Label + (o.IsSelected ? "*" : "")))}");
            foreach (var key in new[] { "5y", "all", "10y" })
            {
                valuation.SelectThermometerRangeCommand.Execute(key);
                await Task.Delay(300);
                window.UpdateLayout();
                app?.TraceQa($"QA thermometer range={key}; points={valuation.ThermometerHistoryPoints.Count}; rangeText='{valuation.ThermometerHistoryRangeText}'; stats='{valuation.ThermometerHistoryStats}'");
                if (key is "5y" or "all") Capture(window, Path.Combine(directory, $"10-valuation-history-{key}.png"));
            }
            var coldSlider = FindDescendants<Slider>(valuationView).FirstOrDefault();
            if (coldSlider is not null) coldSlider.Value = 30; else valuation.ColdThreshold = 30;
            await Task.Delay(300);
            window.UpdateLayout();
            app?.TraceQa($"QA thermometer coldThreshold changed='{valuation.ColdThresholdText}' value={valuation.ColdThreshold}; viaSlider={coldSlider is not null}; slider={coldSlider?.Value}");
            Capture(window, Path.Combine(directory, "10-valuation-history-cold30.png"));
            if (coldSlider is not null) coldSlider.Value = 40; else valuation.ColdThreshold = 40;
            await Task.Delay(200);
            app?.TraceQa($"QA thermometer coldThreshold restored='{valuation.ColdThresholdText}' value={valuation.ColdThreshold}; slider={coldSlider?.Value}");
            var spreadChart = FindDescendants<TimeSeriesChart>(valuationView).FirstOrDefault(c => c.Kind == ChartKind.Spread);
            if (spreadChart is not null)
            {
                await ScrollElementIntoViewAsync(window, spreadChart, 420);
                await Task.Delay(150);
                window.UpdateLayout();
                Capture(window, Path.Combine(directory, "10-valuation-equity.png"));
            }
        }
        valuation.SelectWindowCommand.Execute("5y");
        await Task.Delay(450);
        window.UpdateLayout();
        app?.TraceQa($"QA valuation window5='{valuation.WindowLabel}'; pct='{valuation.SpreadPercentileText}'; points={valuation.SpreadChartPoints.Count}; range='{valuation.SpreadRangeText}'");
        valuation.SelectWindowCommand.Execute("all");
        await Task.Delay(450);
        window.UpdateLayout();
        app?.TraceQa($"QA valuation windowAll='{valuation.WindowLabel}'; pct='{valuation.SpreadPercentileText}'; points={valuation.SpreadChartPoints.Count}");
        valuation.SelectWindowCommand.Execute("10y");
        await Task.Delay(350);
        window.UpdateLayout();

        FindBestScrollViewer(window)?.ScrollToTop();
        await Task.Delay(200);
        app?.TraceQa($"QA interactions completed; restored threshold={drawdown.AppliedThreshold}");
    }

    private static async Task InvokeButtonAsync(Button button)
    {
        var peer = new ButtonAutomationPeer(button);
        if (peer.GetPattern(PatternInterface.Invoke) is IInvokeProvider provider) provider.Invoke();
        await Task.CompletedTask;
    }

    private static async Task<bool> WaitUntilAsync(Func<bool> predicate, int timeoutMs)
    {
        var started = Environment.TickCount64;
        while (Environment.TickCount64 - started < timeoutMs)
        {
            if (predicate()) return true;
            await Task.Delay(150);
        }
        return predicate();
    }

    private static async Task<EstimateView?> ScrollEstimateIntoViewAsync(Window window)
    {
        window.UpdateLayout();
        var estimate = FindDescendant<EstimateView>(window);
        var scroll = FindBestScrollViewer(window);
        if (estimate is null || scroll is null || !estimate.IsVisible) return estimate;
        var position = estimate.TransformToAncestor(scroll).Transform(new Point(0, 0));
        var target = Math.Clamp(scroll.VerticalOffset + position.Y - 10, 0, scroll.ScrollableHeight);
        scroll.ScrollToVerticalOffset(target);
        await Task.Delay(450);
        window.UpdateLayout();
        return estimate;
    }

    private static async Task<T?> ScrollSectionIntoViewAsync<T>(Window window) where T : FrameworkElement
    {
        window.UpdateLayout();
        var section = FindDescendant<T>(window);
        if (section is null) return null;
        await ScrollElementIntoViewAsync(window, section, 10);
        return section;
    }

    private static async Task ScrollElementIntoViewAsync(Window window, FrameworkElement element, double offset)
    {
        window.UpdateLayout();
        var scroll = FindBestScrollViewer(window);
        if (scroll is null || !element.IsVisible) return;
        var position = element.TransformToAncestor(scroll).Transform(new Point(0, 0));
        var target = Math.Clamp(scroll.VerticalOffset + position.Y - offset, 0, scroll.ScrollableHeight);
        scroll.ScrollToVerticalOffset(target);
        await Task.Delay(450);
        window.UpdateLayout();
    }

    private static List<T> FindDescendants<T>(DependencyObject root) where T : DependencyObject
    {
        var result = new List<T>();
        var queue = new Queue<DependencyObject>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            if (node is T match) result.Add(match);
            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++) queue.Enqueue(VisualTreeHelper.GetChild(node, i));
        }
        return result;
    }

    private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
    {
        var queue = new Queue<DependencyObject>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            if (node is T match) return match;
            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++) queue.Enqueue(VisualTreeHelper.GetChild(node, i));
        }
        return null;
    }

    private static T? FindDescendant<T>(DependencyObject root, Func<T, bool> predicate) where T : DependencyObject
    {
        var queue = new Queue<DependencyObject>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            if (node is T match && predicate(match)) return match;
            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++) queue.Enqueue(VisualTreeHelper.GetChild(node, i));
        }
        return null;
    }

    private static string TargetButtonVisibility(MatrixCellUi target, List<Button> buttons) =>
        buttons.Any(b => ReferenceEquals(b.DataContext, target)) ? "yes" : "no";

    private static ScrollViewer? FindBestScrollViewer(DependencyObject root)
    {
        ScrollViewer? best = null;
        var queue = new Queue<DependencyObject>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            if (node is ScrollViewer sv && !HasDataGridAncestor(sv) &&
                (best is null || sv.ScrollableHeight > best.ScrollableHeight))
                best = sv;
            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++) queue.Enqueue(VisualTreeHelper.GetChild(node, i));
        }
        return best;
    }

    private static bool HasDataGridAncestor(DependencyObject node)
    {
        var current = VisualTreeHelper.GetParent(node);
        while (current is not null)
        {
            if (current is DataGrid) return true;
            current = VisualTreeHelper.GetParent(current);
        }
        return false;
    }

    private static ScrollViewer? FindDataGridScrollViewer(DependencyObject root)
    {
        var queue = new Queue<DependencyObject>();
        queue.Enqueue(root);
        DataGrid? grid = null;
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            if (node is DataGrid dg)
            {
                grid = dg;
                break;
            }
            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++) queue.Enqueue(VisualTreeHelper.GetChild(node, i));
        }
        if (grid is null) return null;
        var viewers = new List<ScrollViewer>();
        queue.Clear();
        queue.Enqueue(grid);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            if (node is ScrollViewer sv) viewers.Add(sv);
            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++) queue.Enqueue(VisualTreeHelper.GetChild(node, i));
        }
        return viewers.FirstOrDefault(sv => sv.ScrollableWidth > 0.5 || sv.ScrollableHeight > 0.5)
               ?? viewers.FirstOrDefault();
    }

    private static List<Button> FindAllButtons(DependencyObject root)
    {
        var result = new List<Button>();
        var queue = new Queue<DependencyObject>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            if (node is Button button) result.Add(button);
            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++) queue.Enqueue(VisualTreeHelper.GetChild(node, i));
        }
        return result;
    }

    private static List<RadioButton> FindAllRadioButtons(DependencyObject root)
    {
        var result = new List<RadioButton>();
        var queue = new Queue<DependencyObject>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            if (node is RadioButton radio) result.Add(radio);
            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++) queue.Enqueue(VisualTreeHelper.GetChild(node, i));
        }
        return result;
    }

    private static T? FindByName<T>(DependencyObject root, string name) where T : FrameworkElement =>
        FindDescendant<T>(root, x => x.Name == name);

    private static List<TextBlock> FindAllTextBlocks(DependencyObject root)
    {
        var result = new List<TextBlock>();
        var queue = new Queue<DependencyObject>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            if (node is TextBlock textBlock) result.Add(textBlock);
            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++) queue.Enqueue(VisualTreeHelper.GetChild(node, i));
        }
        return result;
    }

    private static void Capture(Window window, string path)
    {
        window.UpdateLayout();
        var width = Math.Max(1, (int)Math.Round(window.ActualWidth));
        var height = Math.Max(1, (int)Math.Round(window.ActualHeight));
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(window);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }
}
