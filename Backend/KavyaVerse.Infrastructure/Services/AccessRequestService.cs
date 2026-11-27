using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.AccessRequests;
using KavyaVerse.Application.Interfaces;
using KavyaVerse.Core.Entities;
using KavyaVerse.Core.Enums;
using KavyaVerse.Core.Exceptions;
using KavyaVerse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KavyaVerse.Infrastructure.Services;

public class AccessRequestService : IAccessRequestService
{
    private readonly KavyaVerseDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;

    public AccessRequestService(KavyaVerseDbContext dbContext, IAuditLogService auditLogService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
    }

    public async Task<AccessRequestItemDto> CreateRequestAsync(
        int requesterId,
        CreateAccessRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var poem = await _dbContext.Poems
            .Include(p => p.Author)
            .FirstOrDefaultAsync(p => p.Id == request.PoemId && !p.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Poem not found.");

        if (poem.PublicationStatus != PublicationStatus.Published || !poem.Author.IsActive)
        {
            throw new NotFoundException("Poem not found.");
        }

        if (poem.AuthorId == requesterId)
        {
            throw new BadRequestException("You are the author of this poem and already have full access.");
        }

        if (poem.Visibility != PoemVisibility.Private)
        {
            throw new BadRequestException("Access requests are only required for private writings.");
        }

        var alreadyGranted = await _dbContext.PoemAccessGrants
            .AsNoTracking()
            .AnyAsync(g => g.PoemId == poem.Id && g.GrantedToUserId == requesterId && g.IsActive, cancellationToken);

        if (alreadyGranted)
        {
            throw new ConflictException("You already have active access to this poem.");
        }

        var hasPending = await _dbContext.PoemAccessRequests
            .AsNoTracking()
            .AnyAsync(r => r.PoemId == poem.Id && r.RequesterId == requesterId && r.Status == AccessRequestStatus.Pending,
                cancellationToken);

        if (hasPending)
        {
            throw new ConflictException("You already have a pending access request for this poem.");
        }

        var requester = await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == requesterId, cancellationToken)
            ?? throw new NotFoundException("Requester account not found.");

        var now = DateTime.UtcNow;
        var entity = new PoemAccessRequest
        {
            PoemId = poem.Id,
            RequesterId = requesterId,
            Message = string.IsNullOrWhiteSpace(request.Message) ? null : request.Message.Trim(),
            Status = AccessRequestStatus.Pending,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.PoemAccessRequests.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Notify the poem owner so they can review the request in their dashboard.
        _dbContext.Notifications.Add(new Notification
        {
            RecipientUserId = poem.AuthorId,
            ActorUserId = requesterId,
            Type = NotificationType.AccessRequestReceived,
            Title = "New Private Poem Access Request",
            Message = $"{requester.FullName} (@{requester.UserName}) requested access to \"{poem.Title}\".",
            ReferenceType = "PoemAccessRequest",
            ReferenceId = entity.Id,
            ActionUrl = "/dashboard/access-requests",
            CreatedAt = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            requesterId,
            "AccessRequested",
            "PoemAccessRequest",
            entity.Id,
            $"Requested access to poem #{poem.Id} ('{poem.Title}').",
            ipAddress,
            userAgent,
            cancellationToken);

        return await LoadRequestDtoAsync(entity.Id, cancellationToken);
    }

    public async Task<PagedResult<AccessRequestItemDto>> GetReceivedRequestsAsync(
        int ownerId,
        AccessRequestQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.PoemAccessRequests
            .AsNoTracking()
            .Where(r => r.Poem.AuthorId == ownerId && !r.Poem.IsDeleted);

        if (query.Status.HasValue)
        {
            baseQuery = baseQuery.Where(r => r.Status == query.Status.Value);
        }

        return await MaterializePagedAsync(baseQuery.OrderByDescending(r => r.CreatedAt), query, cancellationToken);
    }

    public async Task<PagedResult<AccessRequestItemDto>> GetSentRequestsAsync(
        int requesterId,
        AccessRequestQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.PoemAccessRequests
            .AsNoTracking()
            .Where(r => r.RequesterId == requesterId && !r.Poem.IsDeleted);

        if (query.Status.HasValue)
        {
            baseQuery = baseQuery.Where(r => r.Status == query.Status.Value);
        }

        return await MaterializePagedAsync(baseQuery.OrderByDescending(r => r.CreatedAt), query, cancellationToken);
    }

    public async Task<AccessRequestItemDto> ApproveRequestAsync(
        int requestId,
        int ownerId,
        AccessDecisionDto? decision,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var requestEntity = await LoadOwnedRequestOrThrowAsync(requestId, ownerId, cancellationToken);

        if (requestEntity.Status == AccessRequestStatus.Approved &&
            await _dbContext.PoemAccessGrants.AnyAsync(g => g.PoemId == requestEntity.PoemId && g.GrantedToUserId == requestEntity.RequesterId && g.IsActive, cancellationToken))
        {
            throw new ConflictException("This access request is already approved.");
        }

        if (requestEntity.Status == AccessRequestStatus.Revoked)
        {
            throw new BadRequestException("Revoked requests cannot be re-approved directly. Ask the reader to submit a new request.");
        }

        var now = DateTime.UtcNow;
        requestEntity.Status = AccessRequestStatus.Approved;
        requestEntity.RespondedById = ownerId;
        requestEntity.RespondedAt = now;
        requestEntity.DecisionNote = string.IsNullOrWhiteSpace(decision?.DecisionNote) ? null : decision.DecisionNote.Trim();
        requestEntity.UpdatedAt = now;

        // Deactivate any stale grant on this (PoemId, RequesterId) pair before inserting a fresh active grant.
        var existingGrants = await _dbContext.PoemAccessGrants
            .Where(g => g.PoemId == requestEntity.PoemId && g.GrantedToUserId == requestEntity.RequesterId && g.IsActive)
            .ToListAsync(cancellationToken);
        foreach (var oldGrant in existingGrants)
        {
            oldGrant.IsActive = false;
            oldGrant.RevokedAt = now;
            oldGrant.RevokedById = ownerId;
        }

        var linkedGrant = await _dbContext.PoemAccessGrants
            .FirstOrDefaultAsync(g => g.AccessRequestId == requestEntity.Id, cancellationToken);

        if (linkedGrant is null)
        {
            _dbContext.PoemAccessGrants.Add(new PoemAccessGrant
            {
                PoemId = requestEntity.PoemId,
                GrantedToUserId = requestEntity.RequesterId,
                GrantedByUserId = ownerId,
                AccessRequestId = requestEntity.Id,
                IsActive = true,
                GrantedAt = now
            });
        }
        else
        {
            linkedGrant.IsActive = true;
            linkedGrant.GrantedByUserId = ownerId;
            linkedGrant.GrantedAt = now;
            linkedGrant.RevokedAt = null;
            linkedGrant.RevokedById = null;
        }

        _dbContext.Notifications.Add(new Notification
        {
            RecipientUserId = requestEntity.RequesterId,
            ActorUserId = ownerId,
            Type = NotificationType.AccessRequestApproved,
            Title = "Private Poem Access Approved",
            Message = $"Your request to read \"{requestEntity.Poem.Title}\" was approved.",
            ReferenceType = "Poem",
            ReferenceId = requestEntity.PoemId,
            ActionUrl = $"/poems/{requestEntity.Poem.Slug}",
            CreatedAt = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            ownerId,
            "AccessRequestApproved",
            "PoemAccessRequest",
            requestEntity.Id,
            $"Approved access for user #{requestEntity.RequesterId} on poem #{requestEntity.PoemId}.",
            ipAddress,
            userAgent,
            cancellationToken);

        return await LoadRequestDtoAsync(requestEntity.Id, cancellationToken);
    }

    public async Task<AccessRequestItemDto> RejectRequestAsync(
        int requestId,
        int ownerId,
        AccessDecisionDto? decision,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var requestEntity = await LoadOwnedRequestOrThrowAsync(requestId, ownerId, cancellationToken);

        if (requestEntity.Status != AccessRequestStatus.Pending)
        {
            throw new BadRequestException("Only pending access requests can be rejected.");
        }

        var now = DateTime.UtcNow;
        requestEntity.Status = AccessRequestStatus.Rejected;
        requestEntity.RespondedById = ownerId;
        requestEntity.RespondedAt = now;
        requestEntity.DecisionNote = string.IsNullOrWhiteSpace(decision?.DecisionNote) ? null : decision.DecisionNote.Trim();
        requestEntity.UpdatedAt = now;

        _dbContext.Notifications.Add(new Notification
        {
            RecipientUserId = requestEntity.RequesterId,
            ActorUserId = ownerId,
            Type = NotificationType.AccessRequestRejected,
            Title = "Access Request Declined",
            Message = $"Your request to read \"{requestEntity.Poem.Title}\" was declined.",
            ReferenceType = "Poem",
            ReferenceId = requestEntity.PoemId,
            ActionUrl = "/dashboard/access-requests",
            CreatedAt = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            ownerId,
            "AccessRequestRejected",
            "PoemAccessRequest",
            requestEntity.Id,
            $"Rejected access for user #{requestEntity.RequesterId} on poem #{requestEntity.PoemId}.",
            ipAddress,
            userAgent,
            cancellationToken);

        return await LoadRequestDtoAsync(requestEntity.Id, cancellationToken);
    }

    public async Task<AccessRequestItemDto> RevokeAccessAsync(
        int requestId,
        int ownerId,
        AccessDecisionDto? decision,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var requestEntity = await LoadOwnedRequestOrThrowAsync(requestId, ownerId, cancellationToken);

        var activeGrants = await _dbContext.PoemAccessGrants
            .Where(g => g.PoemId == requestEntity.PoemId && g.GrantedToUserId == requestEntity.RequesterId && g.IsActive)
            .ToListAsync(cancellationToken);

        if (requestEntity.Status != AccessRequestStatus.Approved && activeGrants.Count == 0)
        {
            throw new BadRequestException("Only approved access grants can be revoked.");
        }

        var now = DateTime.UtcNow;
        requestEntity.Status = AccessRequestStatus.Revoked;
        requestEntity.RespondedById = ownerId;
        requestEntity.RespondedAt = now;
        if (!string.IsNullOrWhiteSpace(decision?.DecisionNote))
        {
            requestEntity.DecisionNote = decision.DecisionNote.Trim();
        }
        requestEntity.UpdatedAt = now;

        foreach (var grant in activeGrants)
        {
            grant.IsActive = false;
            grant.RevokedAt = now;
            grant.RevokedById = ownerId;
        }

        _dbContext.Notifications.Add(new Notification
        {
            RecipientUserId = requestEntity.RequesterId,
            ActorUserId = ownerId,
            Type = NotificationType.AccessRevoked,
            Title = "Private Poem Access Revoked",
            Message = $"Your access to \"{requestEntity.Poem.Title}\" has been revoked by the author.",
            ReferenceType = "Poem",
            ReferenceId = requestEntity.PoemId,
            ActionUrl = "/dashboard/access-requests",
            CreatedAt = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            ownerId,
            "AccessRevoked",
            "PoemAccessRequest",
            requestEntity.Id,
            $"Revoked access for user #{requestEntity.RequesterId} on poem #{requestEntity.PoemId}.",
            ipAddress,
            userAgent,
            cancellationToken);

        return await LoadRequestDtoAsync(requestEntity.Id, cancellationToken);
    }

    private async Task<PoemAccessRequest> LoadOwnedRequestOrThrowAsync(
        int requestId,
        int ownerId,
        CancellationToken cancellationToken)
    {
        var entity = await _dbContext.PoemAccessRequests
            .Include(r => r.Poem)
            .FirstOrDefaultAsync(r => r.Id == requestId && !r.Poem.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Access request not found.");

        if (entity.Poem.AuthorId != ownerId)
        {
            throw new ForbiddenAccessException("Only the poem owner can approve, reject, or revoke access requests.");
        }

        return entity;
    }

    private async Task<AccessRequestItemDto> LoadRequestDtoAsync(int requestId, CancellationToken cancellationToken)
    {
        var item = await _dbContext.PoemAccessRequests
            .AsNoTracking()
            .Where(r => r.Id == requestId)
            .Select(r => new AccessRequestItemDto
            {
                Id = r.Id,
                PoemId = r.PoemId,
                PoemTitle = r.Poem.Title,
                PoemSlug = r.Poem.Slug,
                AuthorId = r.Poem.AuthorId,
                AuthorName = r.Poem.Author.FullName,
                AuthorUsername = r.Poem.Author.UserName ?? string.Empty,
                RequesterId = r.RequesterId,
                RequesterName = r.Requester.FullName,
                RequesterUsername = r.Requester.UserName ?? string.Empty,
                RequesterAvatarUrl = r.Requester.ProfilePicturePath,
                Message = r.Message,
                Status = r.Status,
                DecisionNote = r.DecisionNote,
                RespondedAt = r.RespondedAt,
                CreatedAt = r.CreatedAt,
                HasActiveGrant = r.AccessGrant != null && r.AccessGrant.IsActive
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Access request not found.");

        return item;
    }

    private static async Task<PagedResult<AccessRequestItemDto>> MaterializePagedAsync(
        IQueryable<PoemAccessRequest> query,
        AccessRequestQueryDto pagination,
        CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pagination.Page - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .Select(r => new AccessRequestItemDto
            {
                Id = r.Id,
                PoemId = r.PoemId,
                PoemTitle = r.Poem.Title,
                PoemSlug = r.Poem.Slug,
                AuthorId = r.Poem.AuthorId,
                AuthorName = r.Poem.Author.FullName,
                AuthorUsername = r.Poem.Author.UserName ?? string.Empty,
                RequesterId = r.RequesterId,
                RequesterName = r.Requester.FullName,
                RequesterUsername = r.Requester.UserName ?? string.Empty,
                RequesterAvatarUrl = r.Requester.ProfilePicturePath,
                Message = r.Message,
                Status = r.Status,
                DecisionNote = r.DecisionNote,
                RespondedAt = r.RespondedAt,
                CreatedAt = r.CreatedAt,
                HasActiveGrant = r.AccessGrant != null && r.AccessGrant.IsActive
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<AccessRequestItemDto>
        {
            Items = items,
            Page = pagination.Page,
            PageSize = pagination.PageSize,
            TotalCount = totalCount
        };
    }
}
