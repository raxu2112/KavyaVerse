using KavyaVerse.API.Extensions;
using KavyaVerse.Core.Exceptions;
using KavyaVerse.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace KavyaVerse.API.Filters;

/// <summary>
/// Enforces that the authenticated user account is still active and not suspended
/// before permitting write or publish operations.
/// </summary>
public class RequireUnsuspendedUserFilter : IAsyncActionFilter
{
    private readonly KavyaVerseDbContext _dbContext;

    public RequireUnsuspendedUserFilter(KavyaVerseDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var userId = context.HttpContext.User.TryGetUserId();
        if (userId.HasValue)
        {
            var status = await _dbContext.Users
                .AsNoTracking()
                .Where(u => u.Id == userId.Value)
                .Select(u => new { u.IsActive, u.IsSuspended, u.SuspensionReason })
                .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

            if (status is null || !status.IsActive)
            {
                throw new ForbiddenAccessException("This account is deactivated.");
            }

            if (status.IsSuspended)
            {
                var detail = string.IsNullOrWhiteSpace(status.SuspensionReason)
                    ? string.Empty
                    : $" Reason: {status.SuspensionReason}";
                throw new ForbiddenAccessException($"Suspended users cannot perform this action.{detail}");
            }
        }

        await next();
    }
}
