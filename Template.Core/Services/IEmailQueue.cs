using Template.Core.Entities;

namespace Template.Core.Services;

public interface IEmailQueue
{
    Task EnqueueAsync(EmailMessage message);
    Task<List<EmailMessage>> DequeuePendingAsync(int maxItems = 20);
    Task UpdateAsync(EmailMessage message);
}
