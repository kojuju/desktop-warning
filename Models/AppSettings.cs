using System.Collections.ObjectModel;
using DesktopWarning.Common;

namespace DesktopWarning.Models;

public sealed class AppSettings : ObservableObject
{
    private bool _startWithWindows;
    private bool _deferWhenFullscreen = true;
    private int _minPopupGapSeconds = 60;
    private int _activeThresholdMinutes = 3;
    private int _awayThresholdMinutes = 5;
    private int _deferAfterResumeSeconds = 45;
    private int _popupDisplaySeconds = 4;
    private DateTimeOffset? _pauseUntil;
    private ObservableCollection<ReminderRule> _rules = [];

    public bool StartWithWindows
    {
        get => _startWithWindows;
        set => SetProperty(ref _startWithWindows, value);
    }

    public bool DeferWhenFullscreen
    {
        get => _deferWhenFullscreen;
        set => SetProperty(ref _deferWhenFullscreen, value);
    }

    public int MinPopupGapSeconds
    {
        get => _minPopupGapSeconds;
        set => SetProperty(ref _minPopupGapSeconds, value);
    }

    public int ActiveThresholdMinutes
    {
        get => _activeThresholdMinutes;
        set => SetProperty(ref _activeThresholdMinutes, value);
    }

    public int AwayThresholdMinutes
    {
        get => _awayThresholdMinutes;
        set => SetProperty(ref _awayThresholdMinutes, value);
    }

    public int DeferAfterResumeSeconds
    {
        get => _deferAfterResumeSeconds;
        set => SetProperty(ref _deferAfterResumeSeconds, value);
    }

    public int PopupDisplaySeconds
    {
        get => _popupDisplaySeconds;
        set => SetProperty(ref _popupDisplaySeconds, value);
    }

    public DateTimeOffset? PauseUntil
    {
        get => _pauseUntil;
        set => SetProperty(ref _pauseUntil, value);
    }

    public ObservableCollection<ReminderRule> Rules
    {
        get => _rules;
        set => SetProperty(ref _rules, value);
    }
}
