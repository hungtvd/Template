using Microsoft.EntityFrameworkCore;
using Template.Core.Entities;
using Template.Core.Services;

namespace Template.Infrastructure.Repositories;

public class EmailQueueRepository : IEmailQueue
{
    private readonly ApplicationDbContext _db;
    public EmailQueueRepository(ApplicationDbContext db) => _db = db;

    public async Task EnqueueAsync(EmailMessage message)
    {
        message.Status = Core.Enums.EmailStatus.Pending;
        message.CreatedAt = DateTime.UtcNow;
        _db.EmailMessages.Add(message);
        await _db.SaveChangesAsync();
    }

    public async Task<List<EmailMessage>> DequeuePendingAsync(int maxItems = 20)
    {
        var list = await _db.EmailMessages
            .Where(e => e.Status == Template.Core.Enums.EmailStatus.Pending && (e.ScheduledAt == null || e.ScheduledAt <= DateTime.UtcNow))
            .OrderBy(e => e.CreatedAt)
            .Take(maxItems)
            .ToListAsync();

        // mark as Sending to avoid double processing
        foreach (var e in list) e.Status = Template.Core.Enums.EmailStatus.Sending;
        await _db.SaveChangesAsync();
        return list;
    }

    public async Task UpdateAsync(EmailMessage message)
    {
        _db.EmailMessages.Update(message);
        await _db.SaveChangesAsync();
    }
}
