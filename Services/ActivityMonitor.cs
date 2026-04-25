using System.Runtime.InteropServices;
using Microsoft.Win32;
using DesktopWarning.Models;

namespace DesktopWarning.Services;

public sealed class ActivityMonitor : IDisposable
{
    private readonly LogService _logService;
    private bool _isLocked;
    private bool _isSuspended;
    private bool _started;

    public ActivityMonitor(LogService logService)
    {
        _logService = logService;
    }

    public void Start()
    {
        if (_started)
        {
            return;
        }

        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        _started = true;
    }

    public ActivityState GetCurrentState(AppSettings settings)
    {
        if (_isLocked || _isSuspended)
        {
            return ActivityState.Locked;
        }

        var idle = GetIdleTime();
        if (idle >= TimeSpan.FromMinutes(settings.AwayThresholdMinutes))
        {
            return ActivityState.Away;
        }

        if (idle >= TimeSpan.FromMinutes(settings.ActiveThresholdMinutes))
        {
            return ActivityState.Idle;
        }

        return ActivityState.Active;
    }

    public void Dispose()
    {
        if (!_started)
        {
            return;
        }

        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        _started = false;
    }

    private static TimeSpan GetIdleTime()
    {
        var lastInputInfo = new LASTINPUTINFO
        {
            cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>()
        };

        if (!GetLastInputInfo(ref lastInputInfo))
        {
            return TimeSpan.Zero;
        }

        var tickCount = Environment.TickCount64;
        var lastInputTick = lastInputInfo.dwTime;
        var elapsed = Math.Max(0, tickCount - lastInputTick);
        return TimeSpan.FromMilliseconds(elapsed);
    }

    private void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        _isLocked = e.Reason switch
        {
            SessionSwitchReason.SessionLock => true,
            SessionSwitchReason.SessionUnlock => false,
            _ => _isLocked
        };
    }

    private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        _isSuspended = e.Mode switch
        {
            PowerModes.Suspend => true,
            PowerModes.Resume => false,
            _ => _isSuspended
        };
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

    [StructLayout(LayoutKind.Sequential)]
    private struct LASTINPUTINFO
    {
        public uint cbSize;
        public uint dwTime;
    }
}
