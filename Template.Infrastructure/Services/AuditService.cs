using Microsoft.EntityFrameworkCore;
using Template.Core.Entities;
using Template.Core.Services;

namespace Template.Infrastructure.Services;

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _db;
    public AuditService(ApplicationDbContext db) => _db = db;

    public async Task AddAsync(AuditLog log)
    {
        log.ChangedAt = log.ChangedAt == default ? DateTime.UtcNow : log.ChangedAt;
        _db.AuditLogs.Add(log);
        await _db.SaveChangesAsync();
    }

    public async Task<AuditLog?> GetByIdAsync(int id)
    {
        return await _db.AuditLogs.FindAsync(id);
    }

    public async Task<List<AuditLog>> GetByEntityAsync(string entityName, string entityId, int take = 100)
    {
        return await _db.AuditLogs
            .Where(a => a.EntityName == entityName && a.EntityId == entityId)
            .OrderByDescending(a => a.ChangedAt)
            .Take(take)
            .ToListAsync();
    }

    public async Task<List<AuditLog>> SearchAsync(string? entityName = null, string? entityId = null, DateTime? from = null, DateTime? to = null, int skip = 0, int take = 100)
    {
        var q = _db.AuditLogs.AsQueryable();
        if (!string.IsNullOrEmpty(entityName)) q = q.Where(a => a.EntityName == entityName);
        if (!string.IsNullOrEmpty(entityId)) q = q.Where(a => a.EntityId == entityId);
        if (from.HasValue) q = q.Where(a => a.ChangedAt >= from.Value);
        if (to.HasValue) q = q.Where(a => a.ChangedAt <= to.Value);

        return await q.OrderByDescending(a => a.ChangedAt).Skip(skip).Take(take).ToListAsync();
    }
}
