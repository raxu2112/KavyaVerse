using System.Security.Cryptography;
using System.Text;
using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Poems;
using KavyaVerse.Application.DTOs.Social;
using KavyaVerse.Application.Interfaces;
using KavyaVerse.Core.Entities;
using KavyaVerse.Core.Enums;
using KavyaVerse.Core.Exceptions;
using KavyaVerse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KavyaVerse.Infrastructure.Services;

public class SocialService : ISocialService
{
    private readonly KavyaVerseDbContext _dbContext;

    public SocialService(KavyaVerseDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<LikeToggleResultDto> LikePoemAsync(int poemId, int userId, CancellationToken cancellationToken = default)
    {
        var poem = await EnsureCanInteractWithPoemAsync(poemId, userId, null, cancellationToken);

        var alreadyLiked = await _dbContext.Likes
            .AnyAsync(l => l.PoemId == poemId && l.UserId == userId, cancellationToken);

        if (!alreadyLiked)
        {
            _dbContext.Likes.Add(new Like
            {
                PoemId = poemId,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            });
            poem.LikeCount += 1;

            if (poem.AuthorId != userId)
            {
                var actor = await _dbContext.Users.AsNoTracking()
                    .Where(u => u.Id == userId)
                    .Select(u => new { u.FullName, u.UserName })
                    .FirstOrDefaultAsync(cancellationToken);

                var authorWantsLikeNotif = await _dbContext.UserSettings.AsNoTracking()
                    .Where(s => s.UserId == poem.AuthorId)
                    .Select(s => (bool?)s.NotifyOnLike)
                    .FirstOrDefaultAsync(cancellationToken) ?? true;

                if (actor is not null && authorWantsLikeNotif)
                {
                    _dbContext.Notifications.Add(new Notification
                    {
                        RecipientUserId = poem.AuthorId,
                        ActorUserId = userId,
                        Type = NotificationType.PoemLiked,
                        Title = "New Like on Your Writing",
                        Message = $"{actor.FullName} liked \"{poem.Title}\".",
                        ReferenceType = "Poem",
                        ReferenceId = poem.Id,
                        ActionUrl = $"/poems/{poem.Slug}",
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return new LikeToggleResultDto
        {
            PoemId = poemId,
            IsLiked = true,
            LikeCount = poem.LikeCount
        };
    }

    public async Task<LikeToggleResultDto> UnlikePoemAsync(int poemId, int userId, CancellationToken cancellationToken = default)
    {
        var poem = await _dbContext.Poems.FirstOrDefaultAsync(p => p.Id == poemId && !p.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Poem not found.");

        var existing = await _dbContext.Likes
            .FirstOrDefaultAsync(l => l.PoemId == poemId && l.UserId == userId, cancellationToken);

        if (existing is not null)
        {
            _dbContext.Likes.Remove(existing);
            poem.LikeCount = Math.Max(0, poem.LikeCount - 1);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return new LikeToggleResultDto
        {
            PoemId = poemId,
            IsLiked = false,
            LikeCount = poem.LikeCount
        };
    }

    public async Task<BookmarkToggleResultDto> BookmarkPoemAsync(int poemId, int userId, CancellationToken cancellationToken = default)
    {
        await EnsureCanInteractWithPoemAsync(poemId, userId, null, cancellationToken);

        var exists = await _dbContext.Bookmarks.AnyAsync(b => b.PoemId == poemId && b.UserId == userId, cancellationToken);
        if (!exists)
        {
            _dbContext.Bookmarks.Add(new Bookmark
            {
                PoemId = poemId,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            });
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return new BookmarkToggleResultDto { PoemId = poemId, IsBookmarked = true };
    }

    public async Task<BookmarkToggleResultDto> RemoveBookmarkAsync(int poemId, int userId, CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.Bookmarks
            .FirstOrDefaultAsync(b => b.PoemId == poemId && b.UserId == userId, cancellationToken);

        if (existing is not null)
        {
            _dbContext.Bookmarks.Remove(existing);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return new BookmarkToggleResultDto { PoemId = poemId, IsBookmarked = false };
    }

    public async Task<PagedResult<PoemSummaryDto>> GetMyBookmarksAsync(
        int userId,
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        // Only expose bookmarked poems the user is currently authorized to read (Public, own, or actively granted).
        var baseQuery = _dbContext.Bookmarks
            .AsNoTracking()
            .Where(b => b.UserId == userId &&
                        !b.Poem.IsDeleted &&
                        b.Poem.PublicationStatus == PublicationStatus.Published &&
                        b.Poem.Author.IsActive &&
                        (b.Poem.Visibility == PoemVisibility.Public ||
                         b.Poem.AuthorId == userId ||
                         b.Poem.AccessGrants.Any(g => g.GrantedToUserId == userId && g.IsActive)))
            .OrderByDescending(b => b.CreatedAt);

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var rows = await baseQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(b => new
            {
                b.Poem.Id,
                b.Poem.Title,
                b.Poem.Slug,
                b.Poem.ShortDescription,
                b.Poem.Content,
                b.Poem.ContentType,
                b.Poem.Language,
                b.Poem.CoverImagePath,
                b.Poem.CategoryId,
                CategoryName = b.Poem.Category.Name,
                CategorySlug = b.Poem.Category.Slug,
                AuthorId = b.Poem.Author.Id,
                AuthorFullName = b.Poem.Author.FullName,
                AuthorUsername = b.Poem.Author.UserName ?? string.Empty,
                AuthorAvatar = b.Poem.Author.ProfilePicturePath,
                AuthorBio = b.Poem.Author.Bio,
                b.Poem.Visibility,
                b.Poem.PublicationStatus,
                b.Poem.IsFeatured,
                b.Poem.AllowComments,
                b.Poem.ViewCount,
                b.Poem.LikeCount,
                b.Poem.CommentCount,
                b.Poem.PublishedAt,
                b.Poem.CreatedAt,
                b.Poem.UpdatedAt,
                Tags = b.Poem.PoemTags.Select(pt => pt.Tag.Name).OrderBy(n => n).ToList()
            })
            .ToListAsync(cancellationToken);

        var items = rows.Select(p => new PoemSummaryDto
        {
            Id = p.Id,
            Title = p.Title,
            Slug = p.Slug,
            ShortDescription = p.ShortDescription,
            Excerpt = string.IsNullOrWhiteSpace(p.ShortDescription)
                ? (p.Content.Length <= 180 ? p.Content : p.Content[..177].TrimEnd() + "...")
                : p.ShortDescription,
            ContentType = p.ContentType,
            Language = p.Language,
            CoverImageUrl = p.CoverImagePath,
            CategoryId = p.CategoryId,
            CategoryName = p.CategoryName,
            CategorySlug = p.CategorySlug,
            Author = new PoemAuthorSummaryDto
            {
                Id = p.AuthorId,
                FullName = p.AuthorFullName,
                Username = p.AuthorUsername,
                ProfilePictureUrl = p.AuthorAvatar,
                Bio = p.AuthorBio
            },
            Visibility = p.Visibility,
            PublicationStatus = p.PublicationStatus,
            IsFeatured = p.IsFeatured,
            AllowComments = p.AllowComments,
            ViewCount = p.ViewCount,
            LikeCount = p.LikeCount,
            CommentCount = p.CommentCount,
            ReadingTimeMinutes = Math.Max(1, (int)Math.Ceiling(p.Content.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length / 180.0)),
            PublishedAt = p.PublishedAt,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt,
            Tags = p.Tags
        }).ToList();

        return new PagedResult<PoemSummaryDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<FollowToggleResultDto> FollowUserAsync(int targetUserId, int followerId, CancellationToken cancellationToken = default)
    {
        if (targetUserId == followerId)
        {
            throw new BadRequestException("You cannot follow yourself.");
        }

        var targetUser = await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == targetUserId && u.IsActive, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        var exists = await _dbContext.Followers
            .AnyAsync(f => f.FollowerId == followerId && f.FollowingId == targetUserId, cancellationToken);

        if (!exists)
        {
            _dbContext.Followers.Add(new Follower
            {
                FollowerId = followerId,
                FollowingId = targetUserId,
                CreatedAt = DateTime.UtcNow
            });

            var actor = await _dbContext.Users.AsNoTracking()
                .Where(u => u.Id == followerId)
                .Select(u => new { u.FullName, u.UserName })
                .FirstOrDefaultAsync(cancellationToken);

            var wantsFollowNotif = await _dbContext.UserSettings.AsNoTracking()
                .Where(s => s.UserId == targetUserId)
                .Select(s => (bool?)s.NotifyOnFollow)
                .FirstOrDefaultAsync(cancellationToken) ?? true;

            if (actor is not null && wantsFollowNotif)
            {
                _dbContext.Notifications.Add(new Notification
                {
                    RecipientUserId = targetUserId,
                    ActorUserId = followerId,
                    Type = NotificationType.NewFollower,
                    Title = "New Follower",
                    Message = $"{actor.FullName} (@{actor.UserName}) started following you.",
                    ReferenceType = "User",
                    ReferenceId = followerId,
                    ActionUrl = $"/writers/{actor.UserName}",
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var followersCount = await _dbContext.Followers.CountAsync(f => f.FollowingId == targetUserId, cancellationToken);
        return new FollowToggleResultDto
        {
            TargetUserId = targetUser.Id,
            IsFollowing = true,
            FollowersCount = followersCount
        };
    }

    public async Task<FollowToggleResultDto> UnfollowUserAsync(int targetUserId, int followerId, CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.Followers
            .FirstOrDefaultAsync(f => f.FollowerId == followerId && f.FollowingId == targetUserId, cancellationToken);

        if (existing is not null)
        {
            _dbContext.Followers.Remove(existing);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var followersCount = await _dbContext.Followers.CountAsync(f => f.FollowingId == targetUserId, cancellationToken);
        return new FollowToggleResultDto
        {
            TargetUserId = targetUserId,
            IsFollowing = false,
            FollowersCount = followersCount
        };
    }

    public async Task<PagedResult<CommentDto>> GetPoemCommentsAsync(
        int poemId,
        int? currentUserId,
        string? unlistedToken,
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        var poem = await EnsureCanInteractWithPoemAsync(poemId, currentUserId, unlistedToken, cancellationToken);

        var baseQuery = _dbContext.Comments
            .AsNoTracking()
            .Where(c => c.PoemId == poemId && !c.IsDeleted)
            .OrderByDescending(c => c.CreatedAt);

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var items = await baseQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new CommentDto
            {
                Id = c.Id,
                PoemId = c.PoemId,
                UserId = c.UserId,
                AuthorName = c.User.FullName,
                AuthorUsername = c.User.UserName ?? string.Empty,
                AuthorAvatarUrl = c.User.ProfilePicturePath,
                ParentCommentId = c.ParentCommentId,
                Content = c.Content,
                IsEdited = c.IsEdited,
                CanEdit = currentUserId.HasValue && c.UserId == currentUserId.Value,
                CanDelete = currentUserId.HasValue && (c.UserId == currentUserId.Value || poem.AuthorId == currentUserId.Value),
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<CommentDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<CommentDto> AddCommentAsync(
        int poemId,
        int userId,
        CreateCommentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var poem = await EnsureCanInteractWithPoemAsync(poemId, userId, null, cancellationToken);

        if (!poem.AllowComments)
        {
            throw new ForbiddenAccessException("Comments are disabled for this writing.");
        }

        if (request.ParentCommentId.HasValue)
        {
            var parentExists = await _dbContext.Comments
                .AnyAsync(c => c.Id == request.ParentCommentId.Value && c.PoemId == poemId && !c.IsDeleted, cancellationToken);
            if (!parentExists)
            {
                throw new BadRequestException("Parent comment not found on this poem.");
            }
        }

        var trimmed = request.Content.Trim();
        var duplicateCutoff = DateTime.UtcNow.AddSeconds(-30);
        var isSpamDuplicate = await _dbContext.Comments
            .AsNoTracking()
            .AnyAsync(c => c.PoemId == poemId && c.UserId == userId && !c.IsDeleted &&
                           c.CreatedAt >= duplicateCutoff && c.Content == trimmed, cancellationToken);

        if (isSpamDuplicate)
        {
            throw new BadRequestException("Duplicate comment detected. Please wait a moment before posting again.");
        }

        var now = DateTime.UtcNow;
        var comment = new Comment
        {
            PoemId = poemId,
            UserId = userId,
            ParentCommentId = request.ParentCommentId,
            Content = trimmed,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Comments.Add(comment);
        poem.CommentCount += 1;

        var actor = await _dbContext.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.FullName, u.UserName, u.ProfilePicturePath })
            .FirstAsync(cancellationToken);

        if (poem.AuthorId != userId)
        {
            var wantsCommentNotif = await _dbContext.UserSettings.AsNoTracking()
                .Where(s => s.UserId == poem.AuthorId)
                .Select(s => (bool?)s.NotifyOnComment)
                .FirstOrDefaultAsync(cancellationToken) ?? true;

            if (wantsCommentNotif)
            {
                _dbContext.Notifications.Add(new Notification
                {
                    RecipientUserId = poem.AuthorId,
                    ActorUserId = userId,
                    Type = NotificationType.PoemCommented,
                    Title = "New Comment on Your Writing",
                    Message = $"{actor.FullName} commented on \"{poem.Title}\".",
                    ReferenceType = "Poem",
                    ReferenceId = poem.Id,
                    ActionUrl = $"/poems/{poem.Slug}",
                    CreatedAt = now
                });
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CommentDto
        {
            Id = comment.Id,
            PoemId = comment.PoemId,
            UserId = comment.UserId,
            AuthorName = actor.FullName,
            AuthorUsername = actor.UserName ?? string.Empty,
            AuthorAvatarUrl = actor.ProfilePicturePath,
            ParentCommentId = comment.ParentCommentId,
            Content = comment.Content,
            IsEdited = false,
            CanEdit = true,
            CanDelete = true,
            CreatedAt = comment.CreatedAt,
            UpdatedAt = comment.UpdatedAt
        };
    }

    public async Task<CommentDto> UpdateCommentAsync(
        int poemId,
        int commentId,
        int userId,
        UpdateCommentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var comment = await _dbContext.Comments
            .Include(c => c.User)
            .Include(c => c.Poem)
            .FirstOrDefaultAsync(c => c.Id == commentId && c.PoemId == poemId && !c.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Comment not found.");

        if (comment.UserId != userId)
        {
            throw new ForbiddenAccessException("You can only edit your own comments.");
        }

        comment.Content = request.Content.Trim();
        comment.IsEdited = true;
        comment.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CommentDto
        {
            Id = comment.Id,
            PoemId = comment.PoemId,
            UserId = comment.UserId,
            AuthorName = comment.User.FullName,
            AuthorUsername = comment.User.UserName ?? string.Empty,
            AuthorAvatarUrl = comment.User.ProfilePicturePath,
            ParentCommentId = comment.ParentCommentId,
            Content = comment.Content,
            IsEdited = comment.IsEdited,
            CanEdit = true,
            CanDelete = true,
            CreatedAt = comment.CreatedAt,
            UpdatedAt = comment.UpdatedAt
        };
    }

    public async Task DeleteCommentAsync(int poemId, int commentId, int userId, CancellationToken cancellationToken = default)
    {
        var comment = await _dbContext.Comments
            .Include(c => c.Poem)
            .FirstOrDefaultAsync(c => c.Id == commentId && c.PoemId == poemId && !c.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Comment not found.");

        if (comment.UserId != userId && comment.Poem.AuthorId != userId)
        {
            throw new ForbiddenAccessException("You do not have permission to delete this comment.");
        }

        comment.IsDeleted = true;
        comment.DeletedAt = DateTime.UtcNow;
        comment.UpdatedAt = DateTime.UtcNow;
        comment.Poem.CommentCount = Math.Max(0, comment.Poem.CommentCount - 1);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<NotificationDto>> GetNotificationsAsync(
        int userId,
        NotificationQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.RecipientUserId == userId);

        if (query.UnreadOnly)
        {
            baseQuery = baseQuery.Where(n => !n.IsRead);
        }

        baseQuery = baseQuery.OrderByDescending(n => n.CreatedAt);
        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var items = await baseQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                Type = n.Type,
                Title = n.Title,
                Message = n.Message,
                ReferenceType = n.ReferenceType,
                ReferenceId = n.ReferenceId,
                ActionUrl = n.ActionUrl,
                IsRead = n.IsRead,
                ReadAt = n.ReadAt,
                CreatedAt = n.CreatedAt,
                ActorUsername = n.ActorUser != null ? n.ActorUser.UserName : null,
                ActorName = n.ActorUser != null ? n.ActorUser.FullName : null
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<NotificationDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public Task<int> GetUnreadNotificationCountAsync(int userId, CancellationToken cancellationToken = default) =>
        _dbContext.Notifications
            .AsNoTracking()
            .CountAsync(n => n.RecipientUserId == userId && !n.IsRead, cancellationToken);

    public async Task MarkNotificationReadAsync(int notificationId, int userId, CancellationToken cancellationToken = default)
    {
        var notification = await _dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.RecipientUserId == userId, cancellationToken)
            ?? throw new NotFoundException("Notification not found.");

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task MarkAllNotificationsReadAsync(int userId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        await _dbContext.Notifications
            .Where(n => n.RecipientUserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.IsRead, true)
                .SetProperty(n => n.ReadAt, now), cancellationToken);
    }

    public async Task SubmitReportAsync(int reporterId, CreateReportRequestDto request, CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.Reports.AnyAsync(r =>
            r.ReporterId == reporterId &&
            r.Status == ReportStatus.Pending &&
            r.TargetType == request.TargetType &&
            r.TargetPoemId == request.TargetPoemId &&
            r.TargetCommentId == request.TargetCommentId &&
            r.TargetUserId == request.TargetUserId, cancellationToken);

        if (exists)
        {
            throw new ConflictException("You already have an open report for this item.");
        }

        _dbContext.Reports.Add(new Report
        {
            ReporterId = reporterId,
            TargetType = request.TargetType,
            TargetPoemId = request.TargetPoemId,
            TargetCommentId = request.TargetCommentId,
            TargetUserId = request.TargetUserId,
            Reason = request.Reason.Trim(),
            Details = string.IsNullOrWhiteSpace(request.Details) ? null : request.Details.Trim(),
            Status = ReportStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<Poem> EnsureCanInteractWithPoemAsync(
        int poemId,
        int? currentUserId,
        string? unlistedToken,
        CancellationToken cancellationToken)
    {
        var poem = await _dbContext.Poems
            .Include(p => p.Author)
            .FirstOrDefaultAsync(p => p.Id == poemId && !p.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Poem not found.");

        var isAuthor = currentUserId.HasValue && poem.AuthorId == currentUserId.Value;

        if (poem.PublicationStatus != PublicationStatus.Published && !isAuthor)
        {
            throw new NotFoundException("Poem not found.");
        }

        if (!poem.Author.IsActive || (poem.Author.IsSuspended && !isAuthor))
        {
            throw new NotFoundException("Poem not found.");
        }

        if (poem.Visibility == PoemVisibility.Private && !isAuthor)
        {
            var hasGrant = currentUserId.HasValue && await _dbContext.PoemAccessGrants
                .AsNoTracking()
                .AnyAsync(g => g.PoemId == poemId && g.GrantedToUserId == currentUserId.Value && g.IsActive, cancellationToken);

            if (!hasGrant)
            {
                throw new ForbiddenAccessException("You do not have permission to interact with this private poem.");
            }
        }
        else if (poem.Visibility == PoemVisibility.Unlisted && !isAuthor)
        {
            var hasGrant = currentUserId.HasValue && await _dbContext.PoemAccessGrants
                .AsNoTracking()
                .AnyAsync(g => g.PoemId == poemId && g.GrantedToUserId == currentUserId.Value && g.IsActive, cancellationToken);

            var validToken = !string.IsNullOrWhiteSpace(unlistedToken) &&
                             !string.IsNullOrWhiteSpace(poem.UnlistedToken) &&
                             CryptographicOperations.FixedTimeEquals(
                                 Encoding.UTF8.GetBytes(poem.UnlistedToken),
                                 Encoding.UTF8.GetBytes(unlistedToken.Trim()));

            if (!hasGrant && !validToken)
            {
                throw new ForbiddenAccessException("You do not have permission to interact with this unlisted poem.");
            }
        }

        return poem;
    }
}
