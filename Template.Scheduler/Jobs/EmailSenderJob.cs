using Template.Core.Services;
using Template.Core.Entities;

namespace Template.Scheduler.Jobs;

public class EmailSenderJob
{
    private readonly IEmailQueue _queue;
    private readonly IEmailSender _sender;
    private readonly ILogger<EmailSenderJob> _logger;

    public EmailSenderJob(IEmailQueue queue, IEmailSender sender, ILogger<EmailSenderJob> logger)
    {
        _queue = queue;
        _sender = sender;
        _logger = logger;
    }

    public async Task ExecuteAsync()
    {
        _logger.LogInformation("Scheduler EmailSenderJob starting to process queue");
        var items = await _queue.DequeuePendingAsync(50);
        foreach (var item in items)
        {
            try
            {
                var attachments = string.IsNullOrWhiteSpace(item.Attachments) ? null : item.Attachments.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                await _sender.SendAsync(item.To, item.Subject, item.Body, attachments, item.Cc, item.Bcc);
                item.Status = Template.Core.Enums.EmailStatus.Sent;
                item.SentAt = DateTime.UtcNow;
                item.AttemptCount++;
                item.LastError = null;
            }
            catch (Exception ex)
            {
                item.AttemptCount++;
                item.Status = Template.Core.Enums.EmailStatus.Failed;
                item.LastError = ex.Message;
                _logger.LogError(ex, "Failed sending email Id {Id} to {To}", item.Id, item.To);
            }
            await _queue.UpdateAsync(item);
        }
        _logger.LogInformation("Scheduler EmailSenderJob finished processing {Count} items", items.Count);
    }
}
