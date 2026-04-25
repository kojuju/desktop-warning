namespace DesktopWarning.Models;

public sealed class ReminderRuntimeState
{
    public string RuleId { get; set; } = string.Empty;

    public DateTimeOffset? LastCompletedAt { get; set; }

    public DateTimeOffset? LastShownAt { get; set; }

    public DateTimeOffset NextDueAt { get; set; }

    public DateTimeOffset? SnoozedUntil { get; set; }

    public PendingReason? PendingReason { get; set; }

    public DateTimeOffset? PendingSince { get; set; }
}
