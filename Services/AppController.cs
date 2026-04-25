using System.Windows;
using System.Windows.Threading;
using DesktopWarning.Models;
using DesktopWarning.ViewModels;

namespace DesktopWarning.Services;

public sealed class AppController : IDisposable
{
    private readonly System.Windows.Application _application;
    private readonly SettingsService _settingsService;
    private readonly StartupService _startupService;
    private readonly LogService _logService;
    private readonly ActivityMonitor _activityMonitor;
    private readonly FullscreenDetector _fullscreenDetector;
    private readonly ReminderOverlayService _overlayService;
    private readonly TrayIconService _trayIconService;
    private readonly DispatcherTimer _schedulerTimer;

    private MainWindow? _mainWindow;
    private MainWindowViewModel? _mainWindowViewModel;
    private DateTimeOffset? _lastPopupAt;
    private ActivityState _lastActivityState = ActivityState.Active;
    private DateTimeOffset _lastReturnedAt = DateTimeOffset.Now;
    private bool _isProcessingTick;
    private bool _disposed;

    public AppController(
        System.Windows.Application application,
        SettingsService settingsService,
        StartupService startupService,
        LogService logService,
        ActivityMonitor activityMonitor,
        FullscreenDetector fullscreenDetector,
        ReminderOverlayService overlayService)
    {
        _application = application;
        _settingsService = settingsService;
        _startupService = startupService;
        _logService = logService;
        _activityMonitor = activityMonitor;
        _fullscreenDetector = fullscreenDetector;
        _overlayService = overlayService;
        _trayIconService = new TrayIconService();
        _schedulerTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(10)
        };
        _schedulerTimer.Tick += OnSchedulerTick;
    }

    public AppSettings Settings { get; private set; } = new();

    public ApplicationRuntimeState RuntimeState { get; private set; } = new();

    public bool IsExiting { get; private set; }

    public async Task InitializeAsync()
    {
        Settings = await _settingsService.LoadSettingsAsync();
        RuntimeState = await _settingsService.LoadRuntimeStateAsync(Settings);
        _startupService.SetEnabled(Settings.StartWithWindows);

        _activityMonitor.Start();

        _trayIconService.OpenSettingsRequested += ShowMainWindow;
        _trayIconService.TestReminderRequested += () => _ = TriggerTestReminderAsync();
        _trayIconService.PauseRequested += minutes => _ = PauseForMinutesAsync(minutes);
        _trayIconService.ResumeRequested += () => _ = ResumeAsync();
        _trayIconService.ExitRequested += () => _ = ExitAsync();
        _trayIconService.UpdateState(Settings);

        _schedulerTimer.Start();
    }

    public void ShowMainWindow()
    {
        if (_mainWindow is null)
        {
            _mainWindowViewModel = new MainWindowViewModel(this, Settings);
            _mainWindow = new MainWindow(this, _mainWindowViewModel);
            _application.MainWindow = _mainWindow;
        }

        if (!_mainWindow.IsVisible)
        {
            _mainWindow.Show();
        }

        _mainWindow.WindowState = WindowState.Normal;
        _mainWindow.Activate();
    }

    public async Task SaveSettingsAsync()
    {
        _settingsService.Sanitize(Settings);
        _settingsService.SyncRuntimeState(Settings, RuntimeState);
        await _settingsService.SaveSettingsAsync(Settings);
        await _settingsService.SaveRuntimeStateAsync(RuntimeState);
        _startupService.SetEnabled(Settings.StartWithWindows);
        _trayIconService.UpdateState(Settings);
        _mainWindowViewModel?.RefreshState();
    }

    public async Task PauseForMinutesAsync(int minutes)
    {
        Settings.PauseUntil = DateTimeOffset.Now.AddMinutes(minutes);
        await SaveSettingsAsync();
    }

    public async Task ResumeAsync()
    {
        Settings.PauseUntil = null;
        await SaveSettingsAsync();
    }

    public async Task TriggerTestReminderAsync(ReminderRule? rule = null)
    {
        var candidate = rule ?? Settings.Rules.FirstOrDefault(item => item.Enabled);
        if (candidate is null)
        {
            return;
        }

        var state = GetOrCreateState(candidate);
        await ShowReminderAsync(candidate, state, DateTimeOffset.Now);
    }

    public async Task ExitAsync()
    {
        if (IsExiting)
        {
            return;
        }

        IsExiting = true;
        _schedulerTimer.Stop();

        try
        {
            await _settingsService.SaveSettingsAsync(Settings);
            await _settingsService.SaveRuntimeStateAsync(RuntimeState);
        }
        catch (Exception ex)
        {
            LogError("Failed to persist state during shutdown.", ex);
        }

        _activityMonitor.Dispose();
        _trayIconService.Dispose();
        _application.Shutdown();
    }

    public void LogError(string message, Exception exception)
    {
        _logService.LogError(message, exception);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _schedulerTimer.Stop();
        _activityMonitor.Dispose();
        _trayIconService.Dispose();
        _disposed = true;
    }

    private async void OnSchedulerTick(object? sender, EventArgs e)
    {
        if (_isProcessingTick || IsExiting)
        {
            return;
        }

        _isProcessingTick = true;
        try
        {
            await ProcessScheduledRemindersAsync();
        }
        catch (Exception ex)
        {
            LogError("Scheduler tick failed.", ex);
        }
        finally
        {
            _isProcessingTick = false;
        }
    }

    private async Task ProcessScheduledRemindersAsync()
    {
        var now = DateTimeOffset.Now;
        if (Settings.PauseUntil is { } pauseUntil && pauseUntil <= now)
        {
            Settings.PauseUntil = null;
            await SaveSettingsAsync();
        }

        if (Settings.PauseUntil is { } activePause && activePause > now)
        {
            return;
        }

        var activityState = _activityMonitor.GetCurrentState(Settings);
        if (_lastActivityState != ActivityState.Active && activityState == ActivityState.Active)
        {
            _lastReturnedAt = now;
        }

        _lastActivityState = activityState;

        var dueItems = GetDueItems(now).ToList();
        if (dueItems.Count == 0)
        {
            return;
        }

        if (activityState != ActivityState.Active)
        {
            await MarkPendingAsync(dueItems, now, MapPendingReason(activityState));
            return;
        }

        if (dueItems.Any(item => item.State.PendingReason is not null)
            && now - _lastReturnedAt < TimeSpan.FromSeconds(Settings.DeferAfterResumeSeconds))
        {
            return;
        }

        if (Settings.DeferWhenFullscreen && _fullscreenDetector.IsForegroundFullscreen())
        {
            await MarkPendingAsync(dueItems, now, PendingReason.Fullscreen);
            return;
        }

        if (_overlayService.IsShowing)
        {
            return;
        }

        if (_lastPopupAt is { } lastPopup
            && now - lastPopup < TimeSpan.FromSeconds(Settings.MinPopupGapSeconds))
        {
            return;
        }

        var nextReminder = dueItems
            .OrderBy(item => item.Rule.Priority)
            .ThenBy(item => item.State.NextDueAt)
            .First();

        await ShowReminderAsync(nextReminder.Rule, nextReminder.State, now);
    }

    private async Task ShowReminderAsync(ReminderRule rule, ReminderRuntimeState state, DateTimeOffset now)
    {
        state.LastShownAt = now;
        await _settingsService.SaveRuntimeStateAsync(RuntimeState);

        var result = await _overlayService.ShowAsync(rule, Settings.PopupDisplaySeconds);
        var handledAt = DateTimeOffset.Now;
        _lastPopupAt = handledAt;

        state.PendingReason = null;
        state.PendingSince = null;

        switch (result.Action)
        {
            case ReminderAction.Completed:
            case ReminderAction.Acknowledged:
                state.LastCompletedAt = handledAt;
                state.SnoozedUntil = null;
                state.NextDueAt = handledAt.AddMinutes(rule.IntervalMinutes);
                break;
            case ReminderAction.Snoozed:
                state.SnoozedUntil = handledAt.AddMinutes(rule.DefaultSnoozeMinutes);
                state.NextDueAt = state.SnoozedUntil.Value;
                break;
            case ReminderAction.Skipped:
                state.SnoozedUntil = null;
                state.NextDueAt = handledAt.AddMinutes(rule.IntervalMinutes);
                break;
        }

        await _settingsService.SaveRuntimeStateAsync(RuntimeState);
    }

    private IEnumerable<(ReminderRule Rule, ReminderRuntimeState State)> GetDueItems(DateTimeOffset now)
    {
        foreach (var rule in Settings.Rules.Where(item => item.Enabled))
        {
            var state = GetOrCreateState(rule);
            var dueAt = state.SnoozedUntil ?? state.NextDueAt;
            if (dueAt <= now || state.PendingReason is not null)
            {
                yield return (rule, state);
            }
        }
    }

    private ReminderRuntimeState GetOrCreateState(ReminderRule rule)
    {
        var state = RuntimeState.Rules.FirstOrDefault(item => item.RuleId == rule.Id);
        if (state is not null)
        {
            return state;
        }

        state = new ReminderRuntimeState
        {
            RuleId = rule.Id,
            NextDueAt = DateTimeOffset.Now.AddMinutes(rule.IntervalMinutes)
        };
        RuntimeState.Rules.Add(state);
        return state;
    }

    private async Task MarkPendingAsync(
        IEnumerable<(ReminderRule Rule, ReminderRuntimeState State)> dueItems,
        DateTimeOffset now,
        PendingReason reason)
    {
        var updated = false;
        foreach (var (_, state) in dueItems)
        {
            if (state.PendingReason == reason)
            {
                continue;
            }

            state.PendingReason = reason;
            state.PendingSince ??= now;
            updated = true;
        }

        if (updated)
        {
            await _settingsService.SaveRuntimeStateAsync(RuntimeState);
        }
    }

    private static PendingReason MapPendingReason(ActivityState state)
    {
        return state switch
        {
            ActivityState.Away => PendingReason.Away,
            ActivityState.Locked => PendingReason.Locked,
            _ => PendingReason.Inactive
        };
    }
}
