using KavyaVerse.Application.Interfaces;
using KavyaVerse.Core.Entities;
using KavyaVerse.Infrastructure.Persistence;

namespace KavyaVerse.Infrastructure.Services;

public class AuditLogService : IAuditLogService
{
    private readonly KavyaVerseDbContext _dbContext;

    public AuditLogService(KavyaVerseDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task LogAsync(
        int? userId,
        string action,
        string entityType,
        int? entityId = null,
        string? details = null,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default)
    {
        _dbContext.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details,
            IpAddress = ipAddress,
            UserAgent = userAgent?.Length > 300 ? userAgent[..300] : userAgent,
            CreatedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
