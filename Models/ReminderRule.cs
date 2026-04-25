using DesktopWarning.Common;

namespace DesktopWarning.Models;

public sealed class ReminderRule : ObservableObject
{
    private string _id = Guid.NewGuid().ToString("N");
    private string _title = string.Empty;
    private string _message = string.Empty;
    private int _intervalMinutes = 20;
    private bool _enabled = true;
    private int _priority = 1;
    private int _defaultSnoozeMinutes = 5;
    private ReminderDisplayMode _mode = ReminderDisplayMode.Light;

    public string Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Message
    {
        get => _message;
        set => SetProperty(ref _message, value);
    }

    public int IntervalMinutes
    {
        get => _intervalMinutes;
        set => SetProperty(ref _intervalMinutes, value);
    }

    public bool Enabled
    {
        get => _enabled;
        set => SetProperty(ref _enabled, value);
    }

    public int Priority
    {
        get => _priority;
        set => SetProperty(ref _priority, value);
    }

    public int DefaultSnoozeMinutes
    {
        get => _defaultSnoozeMinutes;
        set => SetProperty(ref _defaultSnoozeMinutes, value);
    }

    public ReminderDisplayMode Mode
    {
        get => _mode;
        set => SetProperty(ref _mode, value);
    }
}
