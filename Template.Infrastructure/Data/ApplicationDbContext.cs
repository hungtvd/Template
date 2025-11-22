namespace Template.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Template.Core.Entities;
using System.Text.Json;
using Template.Core.Services;

public class ApplicationDbContext : IdentityDbContext<Microsoft.AspNetCore.Identity.IdentityUser>
{
    private readonly ICurrentUserService? _currentUserService;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ICurrentUserService? currentUserService = null) : base(options)
    {
        _currentUserService = currentUserService;
    }

    public DbSet<EmailMessage> EmailMessages { get; set; } = default!;
    public DbSet<AuditLog> AuditLogs { get; set; } = default!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AuditLog>(b =>
        {
            b.HasKey(a => a.Id);
            b.Property(a => a.EntityName).IsRequired().HasMaxLength(200);
            b.Property(a => a.EntityId).IsRequired().HasMaxLength(200);
            b.HasIndex(a => a.EntityId);
            b.HasIndex(a => a.EntityName);
        });
    }

    public override int SaveChanges()
    {
        CreateAuditLogs();
        UpdateTimestamps();
        return base.SaveChanges();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        CreateAuditLogs();
        UpdateTimestamps();
        return await base.SaveChangesAsync(cancellationToken);
    }

    private void UpdateTimestamps()
    {
        var entries = ChangeTracker.Entries().Where(e => e.Entity is Template.Core.Entities.BaseEntity && (e.State == EntityState.Added || e.State == EntityState.Modified));
        foreach (var entry in entries)
        {
            var entity = (Template.Core.Entities.BaseEntity)entry.Entity;
            if (entry.State == EntityState.Added)
            {
                entity.CreatedAt = DateTime.UtcNow;
            }
            entity.UpdatedAt = DateTime.UtcNow;
        }
    }

    private void CreateAuditLogs()
    {
        var auditEntries = new List<AuditLog>();
        var entries = ChangeTracker.Entries().Where(e => e.Entity is not AuditLog && e.State != EntityState.Unchanged && e.State != EntityState.Detached);

        foreach (var entry in entries)
        {
            var entityName = entry.Entity.GetType().Name;
            string primaryKey = GetPrimaryKeyValue(entry);

            var audit = new AuditLog
            {
                EntityName = entityName,
                EntityId = primaryKey,
                Action = entry.State.ToString(),
                ChangedAt = DateTime.UtcNow,
                ChangedBy = _currentUserService?.GetUserName() ?? _currentUserService?.GetUserId() ?? "SYSTEM"
            };

            var oldValues = new Dictionary<string, object?>();
            var newValues = new Dictionary<string, object?>();

            foreach (var prop in entry.Properties)
            {
                if (prop.Metadata.IsPrimaryKey()) continue;

                var propName = prop.Metadata.Name;
                if (entry.State == EntityState.Added)
                {
                    newValues[propName] = prop.CurrentValue;
                }
                else if (entry.State == EntityState.Deleted)
                {
                    oldValues[propName] = prop.OriginalValue;
                }
                else if (entry.State == EntityState.Modified)
                {
                    if (!Equals(prop.OriginalValue, prop.CurrentValue))
                    {
                        oldValues[propName] = prop.OriginalValue;
                        newValues[propName] = prop.CurrentValue;
                    }
                }
            }

            if (oldValues.Count > 0) audit.OldValues = JsonSerializer.Serialize(oldValues);
            if (newValues.Count > 0) audit.NewValues = JsonSerializer.Serialize(newValues);

            // only record if there is meaningful data
            if (entry.State == EntityState.Added || entry.State == EntityState.Deleted || oldValues.Count > 0 || newValues.Count > 0)
            {
                auditEntries.Add(audit);
            }
        }

        if (auditEntries.Count > 0)
        {
            AuditLogs.AddRange(auditEntries);
        }
    }

    private static string GetPrimaryKeyValue(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry)
    {
        // try to find key property
        var key = entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey());
        if (key != null && key.CurrentValue != null) return key.CurrentValue.ToString()!;

        // fallback: try property named Id
        var idProp = entry.Properties.FirstOrDefault(p => string.Equals(p.Metadata.Name, "Id", StringComparison.OrdinalIgnoreCase));
        if (idProp != null && idProp.CurrentValue != null) return idProp.CurrentValue.ToString()!;

        // last fallback: use runtime hash
        return Guid.NewGuid().ToString();
    }
}
