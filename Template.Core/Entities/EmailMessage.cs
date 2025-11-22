using Template.Core.Enums;
using Template.Core.Entities;

namespace Template.Core.Entities;

public class EmailMessage : BaseEntity
{
    public string To { get; set; } = string.Empty;
    public string? Cc { get; set; }
    public string? Bcc { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    // attachments stored as semicolon-separated file paths (or URLs) for simplicity
    public string? Attachments { get; set; }
    public EmailStatus Status { get; set; } = EmailStatus.Pending;
    public int AttemptCount { get; set; }
    public string? LastError { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? ScheduledAt { get; set; }
}
