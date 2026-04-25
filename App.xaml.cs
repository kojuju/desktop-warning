using System.Windows;
using DesktopWarning.Services;

namespace DesktopWarning;

public partial class App : System.Windows.Application
{
    private AppController? _controller;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var settingsService = new SettingsService();
        var logService = new LogService(settingsService.LogsDirectory);

        _controller = new AppController(
            this,
            settingsService,
            new StartupService(),
            logService,
            new ActivityMonitor(logService),
            new FullscreenDetector(),
            new ReminderOverlayService(logService));

        DispatcherUnhandledException += (_, args) =>
        {
            _controller.LogError("Unhandled dispatcher exception.", args.Exception);
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                _controller.LogError("Unhandled domain exception.", exception);
            }
        };

        await _controller.InitializeAsync();
        _controller.ShowMainWindow();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _controller?.Dispose();
        base.OnExit(e);
    }
}

