using KavyaVerse.Application.Common;
using KavyaVerse.Application.DTOs.Admin;
using KavyaVerse.Application.Interfaces;
using KavyaVerse.Core.Entities;
using KavyaVerse.Core.Enums;
using KavyaVerse.Core.Exceptions;
using KavyaVerse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KavyaVerse.Infrastructure.Services;

public class AdminService : IAdminService
{
    private readonly KavyaVerseDbContext _dbContext;
    private readonly IAuditLogService _auditLogService;

    public AdminService(KavyaVerseDbContext dbContext, IAuditLogService auditLogService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
    }

    public async Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var recentActivity = await _dbContext.ActivityLogs
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .Take(12)
            .Select(a => new AdminActivityItemDto
            {
                Id = a.Id,
                UserId = a.UserId,
                Username = a.User != null ? a.User.UserName : null,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                Details = a.Details,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new AdminDashboardDto
        {
            TotalUsers = await _dbContext.Users.CountAsync(cancellationToken),
            TotalWriters = await _dbContext.Poems.Where(p => !p.IsDeleted).Select(p => p.AuthorId).Distinct().CountAsync(cancellationToken),
            TotalPoems = await _dbContext.Poems.CountAsync(p => !p.IsDeleted, cancellationToken),
            PublishedPoems = await _dbContext.Poems.CountAsync(p => !p.IsDeleted && p.PublicationStatus == PublicationStatus.Published, cancellationToken),
            PrivatePoems = await _dbContext.Poems.CountAsync(p => !p.IsDeleted && p.Visibility == PoemVisibility.Private, cancellationToken),
            PendingReports = await _dbContext.Reports.CountAsync(r => r.Status == ReportStatus.Pending, cancellationToken),
            TotalComments = await _dbContext.Comments.CountAsync(c => !c.IsDeleted, cancellationToken),
            TotalViews = await _dbContext.Poems.Where(p => !p.IsDeleted).SumAsync(p => (long?)p.ViewCount, cancellationToken) ?? 0,
            RecentActivity = recentActivity
        };
    }

    public async Task<PagedResult<AdminUserItemDto>> GetUsersAsync(AdminUsersQueryDto query, CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            baseQuery = baseQuery.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                (u.UserName != null && u.UserName.ToLower().Contains(term)) ||
                (u.Email != null && u.Email.ToLower().Contains(term)));
        }

        if (query.WritersOnly)
        {
            baseQuery = baseQuery.Where(u => u.Poems.Any(p => !p.IsDeleted));
        }

        if (query.SuspendedOnly)
        {
            baseQuery = baseQuery.Where(u => u.IsSuspended || !u.IsActive);
        }

        baseQuery = baseQuery.OrderByDescending(u => u.CreatedAt);
        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var rows = await baseQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                Username = u.UserName ?? string.Empty,
                Email = u.Email ?? string.Empty,
                u.IsActive,
                u.IsSuspended,
                u.SuspensionReason,
                PoemCount = u.Poems.Count(p => !p.IsDeleted),
                PublishedPoemCount = u.Poems.Count(p => !p.IsDeleted && p.PublicationStatus == PublicationStatus.Published),
                u.CreatedAt,
                u.LastLoginAt
            })
            .ToListAsync(cancellationToken);

        var userIds = rows.Select(r => r.Id).ToList();
        var roleLookup = await (from ur in _dbContext.UserRoles
                                join r in _dbContext.Roles on ur.RoleId equals r.Id
                                where userIds.Contains(ur.UserId)
                                select new { ur.UserId, RoleName = r.Name ?? string.Empty })
            .ToListAsync(cancellationToken);

        var items = rows.Select(r => new AdminUserItemDto
        {
            Id = r.Id,
            FullName = r.FullName,
            Username = r.Username,
            Email = r.Email,
            IsActive = r.IsActive,
            IsSuspended = r.IsSuspended,
            SuspensionReason = r.SuspensionReason,
            Roles = roleLookup.Where(x => x.UserId == r.Id).Select(x => x.RoleName).ToList(),
            PoemCount = r.PoemCount,
            PublishedPoemCount = r.PublishedPoemCount,
            CreatedAt = r.CreatedAt,
            LastLoginAt = r.LastLoginAt
        }).ToList();

        return new PagedResult<AdminUserItemDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<AdminUserItemDto> UpdateUserStatusAsync(
        int targetUserId,
        int adminUserId,
        UpdateUserStatusRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        if (targetUserId == adminUserId && (!request.IsActive || request.IsSuspended))
        {
            throw new BadRequestException("Administrators cannot suspend or deactivate their own active account.");
        }

        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        var now = DateTime.UtcNow;
        user.IsActive = request.IsActive;
        user.IsSuspended = request.IsSuspended;
        user.SuspendedAt = request.IsSuspended ? now : null;
        user.SuspensionReason = request.IsSuspended
            ? (string.IsNullOrWhiteSpace(request.SuspensionReason) ? "Suspended by administrator." : request.SuspensionReason.Trim())
            : null;
        user.UpdatedAt = now;

        if (!user.IsActive || user.IsSuspended)
        {
            var activeTokens = await _dbContext.RefreshTokens
                .Where(t => t.UserId == user.Id && t.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.RevokedAt = now;
                token.RevokedByIp = ipAddress;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            adminUserId,
            "UserStatusUpdated",
            "ApplicationUser",
            user.Id,
            $"Set IsActive={user.IsActive}, IsSuspended={user.IsSuspended} for @{user.UserName}.",
            ipAddress,
            userAgent,
            cancellationToken);

        var roles = await (from ur in _dbContext.UserRoles
                           join r in _dbContext.Roles on ur.RoleId equals r.Id
                           where ur.UserId == user.Id
                           select r.Name ?? string.Empty)
            .ToListAsync(cancellationToken);

        return new AdminUserItemDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Username = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            IsActive = user.IsActive,
            IsSuspended = user.IsSuspended,
            SuspensionReason = user.SuspensionReason,
            Roles = roles,
            PoemCount = await _dbContext.Poems.CountAsync(p => p.AuthorId == user.Id && !p.IsDeleted, cancellationToken),
            PublishedPoemCount = await _dbContext.Poems.CountAsync(p => p.AuthorId == user.Id && !p.IsDeleted && p.PublicationStatus == PublicationStatus.Published, cancellationToken),
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt
        };
    }

    public async Task<PagedResult<AdminPoemItemDto>> GetPoemsAsync(AdminPoemsQueryDto query, CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.Poems
            .AsNoTracking()
            .Where(p => !p.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            baseQuery = baseQuery.Where(p =>
                p.Title.ToLower().Contains(term) ||
                p.Author.FullName.ToLower().Contains(term) ||
                (p.Author.UserName != null && p.Author.UserName.ToLower().Contains(term)));
        }

        if (query.Visibility.HasValue)
        {
            baseQuery = baseQuery.Where(p => p.Visibility == query.Visibility.Value);
        }

        if (query.Status.HasValue)
        {
            baseQuery = baseQuery.Where(p => p.PublicationStatus == query.Status.Value);
        }

        baseQuery = baseQuery.OrderByDescending(p => p.CreatedAt);
        var totalCount = await baseQuery.CountAsync(cancellationToken);

        // Enforce privacy: NEVER expose body or excerpt for Private poems in admin listing.
        var rows = await baseQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(p => new
            {
                p.Id,
                p.Title,
                p.Slug,
                p.ShortDescription,
                p.Content,
                p.ContentType,
                p.Language,
                CategoryName = p.Category.Name,
                p.AuthorId,
                AuthorName = p.Author.FullName,
                AuthorUsername = p.Author.UserName ?? string.Empty,
                p.Visibility,
                p.PublicationStatus,
                p.IsFeatured,
                p.ViewCount,
                p.LikeCount,
                p.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var items = rows.Select(p => new AdminPoemItemDto
        {
            Id = p.Id,
            Title = p.Title,
            Slug = p.Slug,
            PublicExcerpt = p.Visibility == PoemVisibility.Public
                ? (string.IsNullOrWhiteSpace(p.ShortDescription)
                    ? (p.Content.Length <= 140 ? p.Content : p.Content[..137] + "...")
                    : p.ShortDescription)
                : "[Private/Unlisted content protected]",
            ContentType = p.ContentType,
            Language = p.Language,
            CategoryName = p.CategoryName,
            AuthorId = p.AuthorId,
            AuthorName = p.AuthorName,
            AuthorUsername = p.AuthorUsername,
            Visibility = p.Visibility,
            PublicationStatus = p.PublicationStatus,
            IsFeatured = p.IsFeatured,
            ViewCount = p.ViewCount,
            LikeCount = p.LikeCount,
            CreatedAt = p.CreatedAt
        }).ToList();

        return new PagedResult<AdminPoemItemDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task ToggleFeaturePoemAsync(int poemId, int adminUserId, bool isFeatured, CancellationToken cancellationToken = default)
    {
        var poem = await _dbContext.Poems.FirstOrDefaultAsync(p => p.Id == poemId && !p.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Poem not found.");

        if (isFeatured && (poem.Visibility != PoemVisibility.Public || poem.PublicationStatus != PublicationStatus.Published))
        {
            throw new BadRequestException("Only published public poems can be featured.");
        }

        poem.IsFeatured = isFeatured;
        poem.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(adminUserId, isFeatured ? "PoemFeatured" : "PoemUnfeatured", "Poem", poem.Id,
            $"Set IsFeatured={isFeatured} on '{poem.Title}'.", cancellationToken: cancellationToken);
    }

    public async Task RemovePoemAsync(
        int poemId,
        int adminUserId,
        string? reason,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var poem = await _dbContext.Poems.FirstOrDefaultAsync(p => p.Id == poemId && !p.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Poem not found.");

        var now = DateTime.UtcNow;
        poem.IsDeleted = true;
        poem.DeletedAt = now;
        poem.UpdatedAt = now;

        _dbContext.Notifications.Add(new Notification
        {
            RecipientUserId = poem.AuthorId,
            ActorUserId = adminUserId,
            Type = NotificationType.ContentModerated,
            Title = "Content Removed by Moderation",
            Message = string.IsNullOrWhiteSpace(reason)
                ? $"Your writing \"{poem.Title}\" was removed by a platform moderator."
                : $"Your writing \"{poem.Title}\" was removed: {reason.Trim()}",
            ReferenceType = "Poem",
            ReferenceId = poem.Id,
            CreatedAt = now
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(adminUserId, "PoemModeratedRemoved", "Poem", poem.Id,
            $"Removed poem '{poem.Title}'. Reason: {reason ?? "None provided"}", ipAddress, userAgent, cancellationToken);
    }

    public async Task<IReadOnlyList<AdminCategoryItemDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Categories
            .AsNoTracking()
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .Select(c => new AdminCategoryItemDto
            {
                Id = c.Id,
                Name = c.Name,
                Slug = c.Slug,
                Description = c.Description,
                IconName = c.IconName,
                DisplayOrder = c.DisplayOrder,
                IsActive = c.IsActive,
                PoemCount = c.Poems.Count(p => !p.IsDeleted)
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminCategoryItemDto> CreateCategoryAsync(UpsertCategoryRequestDto request, int adminUserId, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var slug = SlugHelper.GenerateBaseSlug(name, "category");
        if (await _dbContext.Categories.AnyAsync(c => c.Name == name || c.Slug == slug, cancellationToken))
        {
            throw new ConflictException("A category with this name already exists.");
        }

        var now = DateTime.UtcNow;
        var entity = new Category
        {
            Name = name,
            Slug = slug,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IconName = string.IsNullOrWhiteSpace(request.IconName) ? "BookOpen" : request.IconName.Trim(),
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Categories.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(adminUserId, "CategoryCreated", "Category", entity.Id, $"Created category '{entity.Name}'.", cancellationToken: cancellationToken);

        return new AdminCategoryItemDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Slug = entity.Slug,
            Description = entity.Description,
            IconName = entity.IconName,
            DisplayOrder = entity.DisplayOrder,
            IsActive = entity.IsActive,
            PoemCount = 0
        };
    }

    public async Task<AdminCategoryItemDto> UpdateCategoryAsync(int categoryId, UpsertCategoryRequestDto request, int adminUserId, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == categoryId, cancellationToken)
            ?? throw new NotFoundException("Category not found.");

        var name = request.Name.Trim();
        var slug = SlugHelper.GenerateBaseSlug(name, $"category-{categoryId}");
        var duplicate = await _dbContext.Categories.AnyAsync(c => c.Id != categoryId && (c.Name == name || c.Slug == slug), cancellationToken);
        if (duplicate)
        {
            throw new ConflictException("Another category already uses this name or slug.");
        }

        entity.Name = name;
        entity.Slug = slug;
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        entity.IconName = string.IsNullOrWhiteSpace(request.IconName) ? entity.IconName : request.IconName.Trim();
        entity.DisplayOrder = request.DisplayOrder;
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(adminUserId, "CategoryUpdated", "Category", entity.Id, $"Updated category '{entity.Name}'.", cancellationToken: cancellationToken);

        return new AdminCategoryItemDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Slug = entity.Slug,
            Description = entity.Description,
            IconName = entity.IconName,
            DisplayOrder = entity.DisplayOrder,
            IsActive = entity.IsActive,
            PoemCount = await _dbContext.Poems.CountAsync(p => p.CategoryId == entity.Id && !p.IsDeleted, cancellationToken)
        };
    }

    public async Task DeleteCategoryAsync(int categoryId, int adminUserId, CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == categoryId, cancellationToken)
            ?? throw new NotFoundException("Category not found.");

        var inUse = await _dbContext.Poems.AnyAsync(p => p.CategoryId == categoryId, cancellationToken);
        if (inUse)
        {
            entity.IsActive = false;
            entity.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        else
        {
            _dbContext.Categories.Remove(entity);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await _auditLogService.LogAsync(adminUserId, "CategoryDeleted", "Category", categoryId, $"Deleted/deactivated category '{entity.Name}'.", cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<AdminTagItemDto>> GetTagsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Tags
            .AsNoTracking()
            .OrderByDescending(t => t.PoemTags.Count)
            .ThenBy(t => t.Name)
            .Select(t => new AdminTagItemDto
            {
                Id = t.Id,
                Name = t.Name,
                Slug = t.Slug,
                PoemCount = t.PoemTags.Count(pt => !pt.Poem.IsDeleted),
                CreatedAt = t.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminTagItemDto> CreateTagAsync(CreateTagRequestDto request, int adminUserId, CancellationToken cancellationToken = default)
    {
        var clean = request.Name.Trim().TrimStart('#');
        var slug = SlugHelper.GenerateBaseSlug(clean, $"tag-{Guid.NewGuid():N}"[..12]);
        if (await _dbContext.Tags.AnyAsync(t => t.Name == clean || t.Slug == slug, cancellationToken))
        {
            throw new ConflictException("This tag already exists.");
        }

        var tag = new Tag { Name = clean, Slug = slug, CreatedAt = DateTime.UtcNow };
        _dbContext.Tags.Add(tag);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AdminTagItemDto
        {
            Id = tag.Id,
            Name = tag.Name,
            Slug = tag.Slug,
            PoemCount = 0,
            CreatedAt = tag.CreatedAt
        };
    }

    public async Task DeleteTagAsync(int tagId, int adminUserId, CancellationToken cancellationToken = default)
    {
        var tag = await _dbContext.Tags.FirstOrDefaultAsync(t => t.Id == tagId, cancellationToken)
            ?? throw new NotFoundException("Tag not found.");

        _dbContext.Tags.Remove(tag);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(adminUserId, "TagDeleted", "Tag", tagId, $"Deleted tag '{tag.Name}'.", cancellationToken: cancellationToken);
    }

    public async Task<PagedResult<AdminCommentItemDto>> GetCommentsAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        // Only display comments on Public poems to preserve private poem privacy.
        var baseQuery = _dbContext.Comments
            .AsNoTracking()
            .Where(c => !c.IsDeleted && !c.Poem.IsDeleted && c.Poem.Visibility == PoemVisibility.Public)
            .OrderByDescending(c => c.CreatedAt);

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var items = await baseQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new AdminCommentItemDto
            {
                Id = c.Id,
                PoemId = c.PoemId,
                PoemTitle = c.Poem.Title,
                PoemSlug = c.Poem.Slug,
                AuthorId = c.UserId,
                CommentAuthorUsername = c.User.UserName ?? string.Empty,
                Content = c.Content,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<AdminCommentItemDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task DeleteCommentAsync(int commentId, int adminUserId, CancellationToken cancellationToken = default)
    {
        var comment = await _dbContext.Comments
            .Include(c => c.Poem)
            .FirstOrDefaultAsync(c => c.Id == commentId && !c.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Comment not found.");

        comment.IsDeleted = true;
        comment.DeletedAt = DateTime.UtcNow;
        comment.UpdatedAt = DateTime.UtcNow;
        comment.Poem.CommentCount = Math.Max(0, comment.Poem.CommentCount - 1);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(adminUserId, "CommentModeratedDeleted", "Comment", comment.Id,
            $"Removed comment #{comment.Id} on poem #{comment.PoemId}.", cancellationToken: cancellationToken);
    }

    public async Task<PagedResult<AdminReportItemDto>> GetReportsAsync(AdminReportsQueryDto query, CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.Reports.AsNoTracking();
        if (query.Status.HasValue)
        {
            baseQuery = baseQuery.Where(r => r.Status == query.Status.Value);
        }

        baseQuery = baseQuery.OrderByDescending(r => r.CreatedAt);
        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var items = await baseQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(r => new AdminReportItemDto
            {
                Id = r.Id,
                TargetType = r.TargetType,
                TargetPoemId = r.TargetPoemId,
                TargetPoemTitle = r.TargetPoem != null ? r.TargetPoem.Title : null,
                TargetPoemSlug = r.TargetPoem != null && r.TargetPoem.Visibility == PoemVisibility.Public ? r.TargetPoem.Slug : null,
                TargetCommentId = r.TargetCommentId,
                TargetUserId = r.TargetUserId,
                TargetUsername = r.TargetUser != null ? r.TargetUser.UserName : null,
                ReporterUsername = r.Reporter.UserName ?? string.Empty,
                Reason = r.Reason,
                Details = r.Details,
                Status = r.Status,
                ResolutionNote = r.ResolutionNote,
                ReviewedAt = r.ReviewedAt,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<AdminReportItemDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<AdminReportItemDto> ResolveReportAsync(
        int reportId,
        int adminUserId,
        ResolveReportRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var report = await _dbContext.Reports
            .Include(r => r.Reporter)
            .Include(r => r.TargetPoem)
            .Include(r => r.TargetUser)
            .FirstOrDefaultAsync(r => r.Id == reportId, cancellationToken)
            ?? throw new NotFoundException("Report not found.");

        report.Status = request.Status;
        report.ResolutionNote = string.IsNullOrWhiteSpace(request.ResolutionNote) ? null : request.ResolutionNote.Trim();
        report.ReviewedById = adminUserId;
        report.ReviewedAt = DateTime.UtcNow;
        report.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(adminUserId, "ReportReviewed", "Report", report.Id,
            $"Updated report #{report.Id} status to {report.Status}.", ipAddress, userAgent, cancellationToken);

        return new AdminReportItemDto
        {
            Id = report.Id,
            TargetType = report.TargetType,
            TargetPoemId = report.TargetPoemId,
            TargetPoemTitle = report.TargetPoem?.Title,
            TargetPoemSlug = report.TargetPoem?.Visibility == PoemVisibility.Public ? report.TargetPoem.Slug : null,
            TargetCommentId = report.TargetCommentId,
            TargetUserId = report.TargetUserId,
            TargetUsername = report.TargetUser?.UserName,
            ReporterUsername = report.Reporter.UserName ?? string.Empty,
            Reason = report.Reason,
            Details = report.Details,
            Status = report.Status,
            ResolutionNote = report.ResolutionNote,
            ReviewedAt = report.ReviewedAt,
            CreatedAt = report.CreatedAt
        };
    }

    public async Task<PagedResult<AdminUploadAuditItemDto>> GetUploadsAuditAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.UploadedFiles
            .AsNoTracking()
            .Where(f => !f.IsDeleted)
            .OrderByDescending(f => f.CreatedAt);

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var items = await baseQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(f => new AdminUploadAuditItemDto
            {
                Id = f.Id,
                OriginalFileName = f.OriginalFileName,
                FileExtension = f.FileExtension,
                FileSizeBytes = f.FileSizeBytes,
                UploaderUsername = f.Uploader.UserName ?? string.Empty,
                PoemId = f.PoemId,
                PoemTitle = f.Poem != null ? f.Poem.Title : null,
                PoemVisibility = f.Poem != null ? (PoemVisibility?)f.Poem.Visibility : null,
                CreatedAt = f.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<AdminUploadAuditItemDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task RemoveUploadAsync(int fileId, int adminUserId, CancellationToken cancellationToken = default)
    {
        var file = await _dbContext.UploadedFiles.FirstOrDefaultAsync(f => f.Id == fileId && !f.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Uploaded file not found.");

        file.IsDeleted = true;
        file.DeletedAt = DateTime.UtcNow;
        file.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(adminUserId, "FileModeratedRemoved", "UploadedFile", file.Id,
            $"Removed file '{file.OriginalFileName}'.", cancellationToken: cancellationToken);
    }

    public async Task<PagedResult<AdminAccessRequestAuditItemDto>> GetAccessRequestsAuditAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.PoemAccessRequests
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAt);

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var items = await baseQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(r => new AdminAccessRequestAuditItemDto
            {
                Id = r.Id,
                PoemId = r.PoemId,
                PoemTitle = r.Poem.Title,
                OwnerUsername = r.Poem.Author.UserName ?? string.Empty,
                RequesterUsername = r.Requester.UserName ?? string.Empty,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                RespondedAt = r.RespondedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<AdminAccessRequestAuditItemDto>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<WebsiteSettingsDto> GetWebsiteSettingsAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _dbContext.WebsiteSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken)
            ?? new WebsiteSetting();

        return new WebsiteSettingsDto
        {
            SiteName = settings.SiteName,
            Tagline = settings.Tagline,
            AllowRegistrations = settings.AllowRegistrations,
            RequireEmailVerification = settings.RequireEmailVerification,
            MaxUploadSizeMb = settings.MaxUploadSizeMb,
            MaintenanceMode = settings.MaintenanceMode,
            ContactEmail = settings.ContactEmail,
            UpdatedAt = settings.UpdatedAt
        };
    }

    public async Task<WebsiteSettingsDto> UpdateWebsiteSettingsAsync(WebsiteSettingsDto request, int adminUserId, CancellationToken cancellationToken = default)
    {
        var settings = await _dbContext.WebsiteSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            settings = new WebsiteSetting();
            _dbContext.WebsiteSettings.Add(settings);
        }

        settings.SiteName = request.SiteName.Trim();
        settings.Tagline = request.Tagline.Trim();
        settings.AllowRegistrations = request.AllowRegistrations;
        settings.RequireEmailVerification = request.RequireEmailVerification;
        settings.MaxUploadSizeMb = request.MaxUploadSizeMb;
        settings.MaintenanceMode = request.MaintenanceMode;
        settings.ContactEmail = request.ContactEmail.Trim();
        settings.UpdatedAt = DateTime.UtcNow;
        settings.UpdatedById = adminUserId;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(adminUserId, "WebsiteSettingsUpdated", "WebsiteSetting", settings.Id,
            "Updated global website settings.", cancellationToken: cancellationToken);

        return new WebsiteSettingsDto
        {
            SiteName = settings.SiteName,
            Tagline = settings.Tagline,
            AllowRegistrations = settings.AllowRegistrations,
            RequireEmailVerification = settings.RequireEmailVerification,
            MaxUploadSizeMb = settings.MaxUploadSizeMb,
            MaintenanceMode = settings.MaintenanceMode,
            ContactEmail = settings.ContactEmail,
            UpdatedAt = settings.UpdatedAt
        };
    }
}
