using Template.Core.Entities;

namespace Template.Core.Services;

public interface IAuditService
{
    Task AddAsync(AuditLog log);

    Task<AuditLog?> GetByIdAsync(int id);

    Task<List<AuditLog>> GetByEntityAsync(string entityName, string entityId, int take = 100);

    Task<List<AuditLog>> SearchAsync(string? entityName = null, string? entityId = null, DateTime? from = null, DateTime? to = null, int skip = 0, int take = 100);
}
