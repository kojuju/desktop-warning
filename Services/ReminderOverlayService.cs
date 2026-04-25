using DesktopWarning.Models;
using DesktopWarning.Views;

namespace DesktopWarning.Services;

public sealed class ReminderOverlayService
{
    private readonly LogService _logService;
    private OverlayReminderWindow? _currentWindow;

    public ReminderOverlayService(LogService logService)
    {
        _logService = logService;
    }

    public bool IsShowing => _currentWindow is not null;

    public async Task<ReminderOverlayResult> ShowAsync(ReminderRule rule, int displaySeconds)
    {
        if (_currentWindow is not null)
        {
            return new ReminderOverlayResult(ReminderAction.Snoozed);
        }

        try
        {
            _currentWindow = new OverlayReminderWindow(rule, displaySeconds);
            _currentWindow.Show();
            return await _currentWindow.WaitForCompletionAsync();
        }
        catch (Exception ex)
        {
            _logService.LogError("Failed to show reminder overlay.", ex);
            return new ReminderOverlayResult(rule.Mode == ReminderDisplayMode.Light
                ? ReminderAction.Acknowledged
                : ReminderAction.Snoozed);
        }
        finally
        {
            _currentWindow = null;
        }
    }
}
