using System.IO;
using System.Net;
using System.Net.Http;
using System.Windows;
using System.Windows.Threading;
using BondWeather.App.Services;
using BondWeather.App.ViewModels;
using BondWeather.Core.Data;

namespace BondWeather.App;

public partial class App : Application
{
    public string? ScreenshotDirectory { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        ScreenshotDirectory = ParseScreenshotDirectory(e.Args);
        TraceQa($"startup args=[{string.Join(" | ", e.Args)}] screenshot={ScreenshotDirectory ?? "(none)"}");

        try
        {
            AppPaths.Ensure();
            var handler = new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.All,
                // Keeps the Xueqiu session cookie used by the dividend intraday quotes.
                CookieContainer = new CookieContainer(),
                UseCookies = true,
                ConnectTimeout = TimeSpan.FromSeconds(12),
                PooledConnectionLifetime = TimeSpan.FromMinutes(10),
            };
            var http = new HttpClient(handler)
            {
                // The CSIndex valuation endpoint can take ~20s on a cold cache.
                Timeout = TimeSpan.FromSeconds(45),
            };
            http.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) InvestmentThermometer/1.0 (desktop research tool)");

            var settings = AppSettings.Load();
            var cache = new CacheService();
            var metadata = new BondMetadataStore(AppPaths.ExtraMetadataFile);
            var marketService = new MarketService(new ChinaMoneyClient(http), metadata);
            var bondClient = new ChinaBondClient(http);
            var marketSession = new MarketSession(marketService, cache, bondClient);
            var historySession = new HistorySession(bondClient, cache, settings);
            var csIndexClient = new CsIndexClient(http);
            var valuationSession = new ValuationSession(bondClient, csIndexClient, cache, historySession);
            var dividendClient = new DividendIndexClient(http, csIndexClient);
            var dividendQuoteClient = new DividendQuoteClient(http);
            var efValuationClient = new EfIndexValuationClient(http);
            var xushiluValuationClient = new XushiluValuationClient(http);
            var dividendSession = new DividendSession(dividendClient, dividendQuoteClient, efValuationClient, xushiluValuationClient, cache);
            var goldSession = new GoldSession(new GoldDataClient(http), cache);
            var growthSession = new GrowthSession(dividendClient, dividendQuoteClient, efValuationClient, cache);
            var viewModel = new MainViewModel(marketSession, historySession, valuationSession, dividendSession, goldSession, growthSession, settings);
            var window = new MainWindow { DataContext = viewModel };
            MainWindow = window;
            window.Show();
        }
        catch (Exception ex)
        {
            TryLogError(ex);
            MessageBox.Show($"启动失败：{ex.Message}", "投资温度计", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        TraceDiag($"App.OnExit code={e.ApplicationExitCode}");
        base.OnExit(e);
    }

    internal static void TraceDiag(string message)
    {
        if (Environment.GetEnvironmentVariable("BONDWEATHER_DIAG") != "1") return;
        try
        {
            AppPaths.Ensure();
            File.AppendAllText(Path.Combine(AppPaths.Root, "diag.log"),
                $"[{DateTime.Now:HH:mm:ss.fff}] {message}\n");
        }
        catch
        {
            // Diagnostics are optional.
        }
    }

    private static string? ParseScreenshotDirectory(string[] args)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i].StartsWith("--screenshots=", StringComparison.OrdinalIgnoreCase))
                return args[i]["--screenshots=".Length..].Trim('"');
            if (args[i].Equals("--screenshots", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                return args[i + 1];
        }
        return null;
    }

    internal void TraceQa(string message)
    {
        if (string.IsNullOrWhiteSpace(ScreenshotDirectory)) return;
        try
        {
            Directory.CreateDirectory(ScreenshotDirectory);
            File.AppendAllText(Path.Combine(ScreenshotDirectory, "runner.log"),
                $"[{DateTime.Now:HH:mm:ss.fff}] {message}\n");
        }
        catch
        {
            // QA tracing is optional.
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        TraceQa("Dispatcher exception: " + e.Exception);
        TryLogError(e.Exception);
        MessageBox.Show($"程序遇到未预期的问题：{e.Exception.Message}\n\n可以重新启动程序；若仍出现，请查看 %LOCALAPPDATA%\\BondWeather\\last-error.log。",
            "投资温度计", MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }

    private static void TryLogError(Exception ex)
    {
        try
        {
            AppPaths.Ensure();
            File.AppendAllText(Path.Combine(AppPaths.Root, "last-error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\n\n");
        }
        catch
        {
            // Logging must never cause another failure.
        }
    }
}
