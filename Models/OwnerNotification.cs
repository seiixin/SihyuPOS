using System;

namespace SihyuPOSPayroll.Models
{
    public enum OwnerNotificationSeverity
    {
        Info,
        Warning,
        Critical
    }

    public sealed class OwnerNotification
    {
        public string Title { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;
        public string Icon { get; init; } = "\uE946";
        public OwnerNotificationSeverity Severity { get; init; }
        public DateTime CreatedAt { get; init; } = DateTime.Now;
    }
}
