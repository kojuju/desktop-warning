using Microsoft.Win32;

namespace DesktopWarning.Services;

public sealed class StartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "DesktopWarning";

    public void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        if (key is null)
        {
            return;
        }

        if (enabled)
        {
            var processPath = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(processPath))
            {
                key.SetValue(AppName, $"\"{processPath}\"");
            }
        }
        else
        {
            key.DeleteValue(AppName, false);
        }
    }
}
