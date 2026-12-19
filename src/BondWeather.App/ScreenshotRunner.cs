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
        var names = new[] { "01-market" };
        for (var i = 0; i < names.Length; i++)
        {
            vm.SelectedPageIndex = i;
            app?.TraceQa($"selected page {i}");
            await Task.Delay(900);
            window.UpdateLayout();
            await Task.Delay(250);
            app?.TraceQa($"capturing {names[i]} actual={window.ActualWidth:F0}x{window.ActualHeight:F0} clock={vm.ClockText}");
            Capture(window, Path.Combine(directory, names[i] + ".png"));
            app?.TraceQa($"captured {names[i]}");
            var scroll = FindBestScrollViewer(window);
            if (scroll is not null && scroll.ScrollableHeight > 80)
            {
                scroll.ScrollToVerticalOffset(scroll.ScrollableHeight * 0.5);
                await Task.Delay(250);
                window.UpdateLayout();
                Capture(window, Path.Combine(directory, names[i] + "-mid.png"));
                scroll.ScrollToEnd();
                await Task.Delay(250);
                window.UpdateLayout();
                Capture(window, Path.Combine(directory, names[i] + "-bottom.png"));
                scroll.ScrollToTop();
                await Task.Delay(150);
            }
        }
        await RunInteractionsAsync(window, vm, directory, app);
        await CaptureNarrowLayoutsAsync(window, vm, directory, app);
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
            vm.SelectedPageIndex = i;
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
        app?.TraceQa("QA narrow layouts captured at 1240x820");
    }

    private static async Task RunInteractionsAsync(MainWindow window, MainViewModel vm, string directory, App? app)
    {
        app?.TraceQa("QA interactions start");
        vm.SelectedPageIndex = 0;
        await Task.Delay(800);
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
            foreach (var card in market.Categories)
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
                    app?.TraceQa($"QA monthWeatherPrev period={market.MonthPeriodText}; cells={market.MonthCells.Count}; tradingDays={prevTrading}; canNext={market.CanGoNextMonth}; error={market.HasMonthError}");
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
        if (Math.Abs(drawdown.AppliedThreshold - 1.0) > 1e-9)
        {
            drawdown.ThresholdText = "1";
            drawdown.ApplyThresholdCommand.Execute(null);
            await Task.Delay(300);
        }
        var before = drawdown.Episodes.Count;
        drawdown.ThresholdText = "2";
        drawdown.ApplyThresholdCommand.Execute(null);
        await Task.Delay(450);
        app?.TraceQa($"QA drawdown threshold={drawdown.AppliedThreshold}; episodes {before}->{drawdown.Episodes.Count}; validation='{drawdown.ValidationMessage}'");
        window.UpdateLayout();
        Capture(window, Path.Combine(directory, "08-drawdown-2pct.png"));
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

        drawdown.ThresholdText = "1";
        drawdown.ApplyThresholdCommand.Execute(null);
        await Task.Delay(250);
        vm.SelectedPageIndex = 0;
        await Task.Delay(250);
        app?.TraceQa($"QA interactions completed; restored threshold={drawdown.AppliedThreshold}; page0={vm.SelectedPageIndex}");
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
