using DesktopWarning.Common;
using DesktopWarning.Models;
using DesktopWarning.Services;

namespace DesktopWarning.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private readonly AppController _controller;
    private ReminderRule? _selectedRule;

    public MainWindowViewModel(AppController controller, AppSettings settings)
    {
        _controller = controller;
        Settings = settings;
        DisplayModes = Enum.GetValues<ReminderDisplayMode>();

        AddRuleCommand = new RelayCommand(AddRule);
        RemoveRuleCommand = new RelayCommand(RemoveRule, () => SelectedRule is not null);
        SaveCommand = new RelayCommand(() => _ = _controller.SaveSettingsAsync());
        TestReminderCommand = new RelayCommand(() => _ = _controller.TriggerTestReminderAsync(SelectedRule));
        PauseThirtyMinutesCommand = new RelayCommand(() => _ = _controller.PauseForMinutesAsync(30));
        ResumeCommand = new RelayCommand(() => _ = _controller.ResumeAsync());
    }

    public AppSettings Settings { get; }

    public Array DisplayModes { get; }

    public ReminderRule? SelectedRule
    {
        get => _selectedRule;
        set
        {
            if (SetProperty(ref _selectedRule, value))
            {
                RemoveRuleCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string PauseStatus
    {
        get
        {
            return Settings.PauseUntil is { } pauseUntil && pauseUntil > DateTimeOffset.Now
                ? $"当前已暂停提醒，恢复时间：{pauseUntil:HH:mm}"
                : "当前提醒状态：正常";
        }
    }

    public RelayCommand AddRuleCommand { get; }

    public RelayCommand RemoveRuleCommand { get; }

    public RelayCommand SaveCommand { get; }

    public RelayCommand TestReminderCommand { get; }

    public RelayCommand PauseThirtyMinutesCommand { get; }

    public RelayCommand ResumeCommand { get; }

    public void RefreshState()
    {
        OnPropertyChanged(nameof(PauseStatus));
        RemoveRuleCommand.RaiseCanExecuteChanged();
    }

    private void AddRule()
    {
        var rule = new ReminderRule
        {
            Title = "新提醒",
            Message = "给自己一个短暂休息的机会",
            IntervalMinutes = 30,
            DefaultSnoozeMinutes = 5,
            Priority = Math.Min(Settings.Rules.Count + 1, 10),
            Mode = ReminderDisplayMode.Standard
        };

        Settings.Rules.Add(rule);
        SelectedRule = rule;
        RefreshState();
    }

    private void RemoveRule()
    {
        if (SelectedRule is null)
        {
            return;
        }

        Settings.Rules.Remove(SelectedRule);
        SelectedRule = Settings.Rules.FirstOrDefault();
        RefreshState();
    }
}
