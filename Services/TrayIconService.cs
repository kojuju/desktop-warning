using System.Drawing;
using DesktopWarning.Models;
using Forms = System.Windows.Forms;

namespace DesktopWarning.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Forms.ToolStripMenuItem _resumeItem;

    public TrayIconService()
    {
        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = SystemIcons.Information,
            Visible = true,
            Text = "Desktop Warning"
        };

        var menu = new Forms.ContextMenuStrip();

        var openItem = new Forms.ToolStripMenuItem("打开设置");
        openItem.Click += (_, _) => OpenSettingsRequested?.Invoke();

        var testItem = new Forms.ToolStripMenuItem("测试提醒");
        testItem.Click += (_, _) => TestReminderRequested?.Invoke();

        var pauseThirtyItem = new Forms.ToolStripMenuItem("暂停 30 分钟");
        pauseThirtyItem.Click += (_, _) => PauseRequested?.Invoke(30);

        var pauseSixtyItem = new Forms.ToolStripMenuItem("暂停 60 分钟");
        pauseSixtyItem.Click += (_, _) => PauseRequested?.Invoke(60);

        _resumeItem = new Forms.ToolStripMenuItem("恢复提醒");
        _resumeItem.Click += (_, _) => ResumeRequested?.Invoke();

        var exitItem = new Forms.ToolStripMenuItem("退出");
        exitItem.Click += (_, _) => ExitRequested?.Invoke();

        menu.Items.Add(openItem);
        menu.Items.Add(testItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(pauseThirtyItem);
        menu.Items.Add(pauseSixtyItem);
        menu.Items.Add(_resumeItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(exitItem);

        _notifyIcon.ContextMenuStrip = menu;
        _notifyIcon.DoubleClick += (_, _) => OpenSettingsRequested?.Invoke();
    }

    public event Action? OpenSettingsRequested;

    public event Action? TestReminderRequested;

    public event Action<int>? PauseRequested;

    public event Action? ResumeRequested;

    public event Action? ExitRequested;

    public void UpdateState(AppSettings settings)
    {
        var isPaused = settings.PauseUntil is { } pauseUntil && pauseUntil > DateTimeOffset.Now;
        _notifyIcon.Text = isPaused ? "Desktop Warning (Paused)" : "Desktop Warning";
        _resumeItem.Enabled = isPaused;
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
