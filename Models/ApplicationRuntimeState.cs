namespace DesktopWarning.Models;

public sealed class ApplicationRuntimeState
{
    public List<ReminderRuntimeState> Rules { get; set; } = [];
}
