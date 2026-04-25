using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using DesktopWarning.Models;

namespace DesktopWarning.Services;

public sealed class SettingsService
{
    private readonly JsonSerializerOptions _serializerOptions;

    public SettingsService()
    {
        DataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DesktopWarning");
        LogsDirectory = Path.Combine(DataDirectory, "logs");
        SettingsFilePath = Path.Combine(DataDirectory, "settings.json");
        RuntimeStateFilePath = Path.Combine(DataDirectory, "runtime-state.json");

        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(LogsDirectory);

        _serializerOptions = new JsonSerializerOptions
        {
            WriteIndented = true
        };
        _serializerOptions.Converters.Add(new JsonStringEnumConverter());
    }

    public string DataDirectory { get; }

    public string LogsDirectory { get; }

    public string SettingsFilePath { get; }

    public string RuntimeStateFilePath { get; }

    public async Task<AppSettings> LoadSettingsAsync()
    {
        if (!File.Exists(SettingsFilePath))
        {
            var defaults = CreateDefaultSettings();
            await SaveSettingsAsync(defaults);
            return defaults;
        }

        await using var stream = File.OpenRead(SettingsFilePath);
        var settings = await JsonSerializer.DeserializeAsync<AppSettings>(stream, _serializerOptions)
            ?? CreateDefaultSettings();

        return Sanitize(settings);
    }

    public async Task SaveSettingsAsync(AppSettings settings)
    {
        Sanitize(settings);

        await using var stream = File.Create(SettingsFilePath);
        await JsonSerializer.SerializeAsync(stream, settings, _serializerOptions);
    }

    public async Task<ApplicationRuntimeState> LoadRuntimeStateAsync(AppSettings settings)
    {
        ApplicationRuntimeState runtimeState;

        if (!File.Exists(RuntimeStateFilePath))
        {
            runtimeState = new ApplicationRuntimeState();
        }
        else
        {
            await using var stream = File.OpenRead(RuntimeStateFilePath);
            runtimeState = await JsonSerializer.DeserializeAsync<ApplicationRuntimeState>(stream, _serializerOptions)
                ?? new ApplicationRuntimeState();
        }

        SyncRuntimeState(settings, runtimeState);
        await SaveRuntimeStateAsync(runtimeState);
        return runtimeState;
    }

    public async Task SaveRuntimeStateAsync(ApplicationRuntimeState runtimeState)
    {
        await using var stream = File.Create(RuntimeStateFilePath);
        await JsonSerializer.SerializeAsync(stream, runtimeState, _serializerOptions);
    }

    public void SyncRuntimeState(AppSettings settings, ApplicationRuntimeState runtimeState)
    {
        runtimeState.Rules.RemoveAll(entry => settings.Rules.All(rule => rule.Id != entry.RuleId));

        var now = DateTimeOffset.Now;
        foreach (var rule in settings.Rules)
        {
            var existing = runtimeState.Rules.FirstOrDefault(entry => entry.RuleId == rule.Id);
            if (existing is null)
            {
                runtimeState.Rules.Add(new ReminderRuntimeState
                {
                    RuleId = rule.Id,
                    NextDueAt = now.AddMinutes(rule.IntervalMinutes)
                });
                continue;
            }

            if (existing.NextDueAt == default)
            {
                existing.NextDueAt = (existing.LastCompletedAt ?? now).AddMinutes(rule.IntervalMinutes);
            }
        }
    }

    public AppSettings Sanitize(AppSettings settings)
    {
        settings.MinPopupGapSeconds = Math.Clamp(settings.MinPopupGapSeconds, 15, 600);
        settings.ActiveThresholdMinutes = Math.Clamp(settings.ActiveThresholdMinutes, 1, 30);
        settings.AwayThresholdMinutes = Math.Clamp(settings.AwayThresholdMinutes, settings.ActiveThresholdMinutes + 1, 120);
        settings.DeferAfterResumeSeconds = Math.Clamp(settings.DeferAfterResumeSeconds, 5, 300);
        settings.PopupDisplaySeconds = Math.Clamp(settings.PopupDisplaySeconds, 2, 10);
        settings.Rules ??= [];

        foreach (var rule in settings.Rules)
        {
            rule.Id = string.IsNullOrWhiteSpace(rule.Id) ? Guid.NewGuid().ToString("N") : rule.Id;
            rule.Title = string.IsNullOrWhiteSpace(rule.Title) ? "新提醒" : rule.Title.Trim();
            rule.Message = string.IsNullOrWhiteSpace(rule.Message) ? $"{rule.Title}时间到了" : rule.Message.Trim();
            rule.IntervalMinutes = Math.Clamp(rule.IntervalMinutes, 1, 240);
            rule.DefaultSnoozeMinutes = Math.Clamp(rule.DefaultSnoozeMinutes, 1, 60);
            rule.Priority = Math.Clamp(rule.Priority, 1, 10);
        }

        if (settings.Rules.Count == 0)
        {
            settings.Rules = CreateDefaultSettings().Rules;
        }

        return settings;
    }

    private static AppSettings CreateDefaultSettings()
    {
        return new AppSettings
        {
            StartWithWindows = false,
            DeferWhenFullscreen = true,
            MinPopupGapSeconds = 60,
            ActiveThresholdMinutes = 3,
            AwayThresholdMinutes = 5,
            DeferAfterResumeSeconds = 45,
            PopupDisplaySeconds = 4,
            Rules = new ObservableCollection<ReminderRule>
            {
                new()
                {
                    Id = "blink",
                    Title = "眨眼",
                    Message = "该眨眨眼了，看看远处吧",
                    IntervalMinutes = 20,
                    DefaultSnoozeMinutes = 5,
                    Priority = 1,
                    Mode = ReminderDisplayMode.Light
                },
                new()
                {
                    Id = "drink-water",
                    Title = "喝水",
                    Message = "喝口水，补充一下水分",
                    IntervalMinutes = 60,
                    DefaultSnoozeMinutes = 10,
                    Priority = 2,
                    Mode = ReminderDisplayMode.Standard
                },
                new()
                {
                    Id = "stretch",
                    Title = "活动身体",
                    Message = "起身活动一下，放松肩颈和腰背",
                    IntervalMinutes = 90,
                    DefaultSnoozeMinutes = 10,
                    Priority = 3,
                    Mode = ReminderDisplayMode.Standard
                }
            }
        };
    }
}
