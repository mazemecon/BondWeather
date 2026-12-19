using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using BondWeather.App.Services;
using BondWeather.App.ViewModels;

namespace BondWeather.App;

public partial class MainWindow : Window
{
    private bool _loaded;

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        StateChanged += (_, _) => UpdateMaximizeButton();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_loaded) return;
        _loaded = true;
        var app = Application.Current as App;
        app?.TraceQa("Loaded");
        if (DataContext is not MainViewModel vm) return;
        try
        {
            await vm.InitializeAsync();
            app?.TraceQa("InitializeAsync completed");
        }
        catch (Exception ex)
        {
            app?.TraceQa("InitializeAsync failed: " + ex);
            throw;
        }

        var screenshotDir = app?.ScreenshotDirectory;
        if (!string.IsNullOrWhiteSpace(screenshotDir))
        {
            try
            {
                await ScreenshotRunner.RunAsync(this, vm, screenshotDir, app);
                app?.TraceQa("ScreenshotRunner completed");
            }
            catch (Exception ex)
            {
                app?.TraceQa("ScreenshotRunner failed: " + ex);
            }
            finally
            {
                Application.Current.Shutdown(0);
                if (!string.IsNullOrWhiteSpace(screenshotDir)) Environment.Exit(0);
            }
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
                // The button may have been released while Windows was processing the drag.
            }
        }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e) => ToggleMaximize();
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void UpdateMaximizeButton()
    {
        if (MaximizeButton is not null)
            MaximizeButton.Content = WindowState == WindowState.Maximized ? "❐" : "□";
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        App.TraceDiag("MainWindow.Closed start");
        if (DataContext is MainViewModel vm) vm.Dispose();
        App.TraceDiag("MainWindow.Closed end");
        // Be explicit: custom chrome and a background clock loop should never
        // leave a hidden process after the user closes the only window.
        Dispatcher.BeginInvoke(new Action(() =>
        {
            App.TraceDiag("explicit Shutdown begin");
            Application.Current?.Shutdown(0);
            App.TraceDiag("explicit Shutdown returned");
            // The main window is the only UI surface. Make process exit
            // deterministic even if a WPF subsystem leaves a dispatcher operation pending.
            Environment.Exit(0);
        }), System.Windows.Threading.DispatcherPriority.Send);
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        try
        {
            var handle = new WindowInteropHelper(this).Handle;
            var preference = 2; // DWMWCP_ROUND
            _ = DwmSetWindowAttribute(handle, 33, ref preference, sizeof(int));
        }
        catch
        {
            // Windows 10 does not support the corner preference; square corners are fine.
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
